using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Shared.Entities;
using MoldLifeSys.Web.Common;

namespace MoldLifeSys.Web.Services;

public interface IDictionaryService
{
    Task<List<DictionaryDto>> ListByTypeAsync(string dictType);
    Task<DictionaryDto?> GetByIdAsync(int id);
    Task<int> SaveAsync(DictionarySaveRequest req);
    Task DeleteAsync(int id);
    Task<Dictionary<string, List<DictionaryDto>>> ListAllGroupedAsync();
    /// <summary>加载字典缓存（按类型），返回 Id -> DictValue。</summary>
    Task<Dictionary<int, string>> GetNameMapAsync(string dictType);
    /// <summary>加载字典缓存（按类型），返回 Id -> DictKey。用于按 DictKey 关联其他配置表。</summary>
    Task<Dictionary<int, string>> GetKeyMapAsync(string dictType);
}

public class DictionaryService : IDictionaryService
{
    private readonly MoldLifeDbContext _db;
    private readonly IMemoryCache _cache;

    public DictionaryService(MoldLifeDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<List<DictionaryDto>> ListByTypeAsync(string dictType)
    {
        var list = await _db.Dictionaries.AsNoTracking()
            .Where(x => x.DictType == dictType && x.IsEnabled)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new DictionaryDto
            {
                Id = x.Id, DictType = x.DictType, DictKey = x.DictKey,
                DictValue = x.DictValue, SortOrder = x.SortOrder,
                IsEnabled = x.IsEnabled, Remark = x.Remark,
            }).ToListAsync();
        return list;
    }

    public async Task<DictionaryDto?> GetByIdAsync(int id)
    {
        var x = await _db.Dictionaries.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (x is null) return null;
        return new DictionaryDto
        {
            Id = x.Id, DictType = x.DictType, DictKey = x.DictKey,
            DictValue = x.DictValue, SortOrder = x.SortOrder,
            IsEnabled = x.IsEnabled, Remark = x.Remark,
        };
    }

    public async Task<int> SaveAsync(DictionarySaveRequest req)
    {
        // DictKey 处理：
        // - MachineNo 类型必填（机台号本身，需与 Mold.CurrentMachineNo 字符串对齐匹配）
        // - 其他类型留空时由系统自动用 DictValue 填充，用户只需填一个易理解的中文名称
        var isMachineNo = string.Equals(req.DictType, DictTypes.MachineNo, StringComparison.OrdinalIgnoreCase);
        var dictKey = (req.DictKey ?? string.Empty).Trim();
        var dictValue = (req.DictValue ?? string.Empty).Trim();
        if (isMachineNo)
        {
            if (dictKey.Length == 0)
                throw new BadRequestException("机台号（Key）必填");
        }
        else
        {
            if (dictKey.Length == 0) dictKey = dictValue;
        }
        req.DictKey = dictKey;
        req.DictValue = dictValue;

        Dictionary? entity;
        if (req.Id is int id && id > 0)
        {
            entity = await _db.Dictionaries.FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new NotFoundException("字典项不存在");
            entity.DictType = req.DictType;
            entity.DictKey = req.DictKey;
            entity.DictValue = req.DictValue;
            entity.SortOrder = req.SortOrder;
            entity.IsEnabled = req.IsEnabled;
            entity.Remark = req.Remark;
        }
        else
        {
            entity = new Dictionary
            {
                DictType = req.DictType,
                DictKey = req.DictKey,
                DictValue = req.DictValue,
                SortOrder = req.SortOrder,
                IsEnabled = req.IsEnabled,
                Remark = req.Remark,
            };
            _db.Dictionaries.Add(entity);
        }
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new BadRequestException("同类型下已存在相同 Key");
        }
        ClearCache(req.DictType);
        return entity.Id;
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _db.Dictionaries.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new NotFoundException("字典项不存在");
        var type = entity.DictType;
        _db.Dictionaries.Remove(entity);
        await _db.SaveChangesAsync();
        ClearCache(type);
    }

    public async Task<Dictionary<string, List<DictionaryDto>>> ListAllGroupedAsync()
    {
        var list = await _db.Dictionaries.AsNoTracking()
            .Where(x => x.IsEnabled)
            .OrderBy(x => x.DictType).ThenBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new DictionaryDto
            {
                Id = x.Id, DictType = x.DictType, DictKey = x.DictKey,
                DictValue = x.DictValue, SortOrder = x.SortOrder,
                IsEnabled = x.IsEnabled, Remark = x.Remark,
            }).ToListAsync();
        return list.GroupBy(x => x.DictType).ToDictionary(g => g.Key, g => g.ToList());
    }

    public async Task<Dictionary<int, string>> GetNameMapAsync(string dictType)
    {
        var cacheKey = $"dictmap_{dictType}";
        if (!_cache.TryGetValue(cacheKey, out Dictionary<int, string> map))
        {
            var list = await _db.Dictionaries.AsNoTracking()
                .Where(x => x.DictType == dictType && x.IsEnabled)
                .Select(x => new { x.Id, x.DictValue }).ToListAsync();
            map = list.ToDictionary(x => x.Id, x => x.DictValue);
            _cache.Set(cacheKey, map, TimeSpan.FromMinutes(10));
        }
        return map;
    }

    public async Task<Dictionary<int, string>> GetKeyMapAsync(string dictType)
    {
        var cacheKey = $"dictkeymap_{dictType}";
        if (_cache.TryGetValue(cacheKey, out Dictionary<int, string>? cached) && cached is not null)
            return cached;

        var list = await _db.Dictionaries.AsNoTracking()
            .Where(x => x.DictType == dictType && x.IsEnabled)
            .Select(x => new { x.Id, x.DictKey }).ToListAsync();
        var map = list.ToDictionary(x => x.Id, x => x.DictKey);
        _cache.Set(cacheKey, map, TimeSpan.FromMinutes(10));
        return map;
    }

    private void ClearCache(string? dictType)
    {
        if (!string.IsNullOrEmpty(dictType))
        {
            _cache.Remove($"dictmap_{dictType}");
            _cache.Remove($"dictkeymap_{dictType}");
        }
    }
}

public static class DbUpdateExceptionExtensions
{
    public static bool IsUniqueViolation(this DbUpdateException ex)
    {
        // SQL Server 唯一索引冲突号 2627/2601
        var inner = ex.InnerException as Microsoft.Data.SqlClient.SqlException;
        return inner?.Number == 2627 || inner?.Number == 2601;
    }
}
