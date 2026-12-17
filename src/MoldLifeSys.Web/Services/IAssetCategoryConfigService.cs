using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Shared.Entities;
using MoldLifeSys.Web.Common;

namespace MoldLifeSys.Web.Services;

public interface IAssetCategoryConfigService
{
    Task<List<AssetCategoryConfigDto>> ListAllAsync();
    Task<AssetCategoryConfigDto?> GetByCategoryKeyAsync(string categoryDictKey);
    Task<AssetCategoryConfigDto?> GetByIdAsync(int id);
    Task<int> SaveAsync(AssetCategoryConfigSaveRequest req);
    Task DeleteAsync(int id);
    /// <summary>根据分类 DictKey 获取其可用操作列表（未配置时回退到默认 MoldFull 操作集）。</summary>
    Task<List<string>> GetAvailableOperationsAsync(string? categoryDictKey);
}

public class AssetCategoryConfigService : IAssetCategoryConfigService
{
    private const string CacheKey = "asset_category_configs";
    private readonly MoldLifeDbContext _db;
    private readonly IMemoryCache _cache;

    public AssetCategoryConfigService(MoldLifeDbContext db, IMemoryCache cache)
    {
        _db = db; _cache = cache;
    }

    /// <summary>
    /// 读取分类配置缓存。列表页/详情页映射会并行调用本服务，
    /// 因此这里统一走内存缓存，避免同一 DbContext 上的并发查询。
    /// </summary>
    private async Task<List<AssetCategoryConfigDto>> GetCachedListAsync()
    {
        if (!_cache.TryGetValue(CacheKey, out List<AssetCategoryConfigDto> list))
        {
            var rows = await _db.AssetCategoryConfigs.AsNoTracking()
                .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
                .ToListAsync();
            list = rows.Select(ToDto).ToList();
            _cache.Set(CacheKey, list, TimeSpan.FromMinutes(10));
        }
        return list;
    }

    public async Task<List<AssetCategoryConfigDto>> ListAllAsync()
    {
        var list = await GetCachedListAsync();
        return list.ToList();
    }

    public async Task<AssetCategoryConfigDto?> GetByCategoryKeyAsync(string categoryDictKey)
    {
        if (string.IsNullOrWhiteSpace(categoryDictKey)) return null;
        var list = await GetCachedListAsync();
        return list.FirstOrDefault(x => x.CategoryDictKey == categoryDictKey);
    }

    public async Task<AssetCategoryConfigDto?> GetByIdAsync(int id)
    {
        var e = await _db.AssetCategoryConfigs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return e is null ? null : ToDto(e);
    }

    public async Task<int> SaveAsync(AssetCategoryConfigSaveRequest req)
    {
        AssetCategoryConfig? entity;
        if (req.Id is int id && id > 0)
        {
            entity = await _db.AssetCategoryConfigs.FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new NotFoundException("资产分类配置不存在");
        }
        else
        {
            entity = new AssetCategoryConfig { CategoryDictKey = req.CategoryDictKey };
            _db.AssetCategoryConfigs.Add(entity);
        }
        entity.CategoryDictKey = req.CategoryDictKey;
        entity.CategoryName = req.CategoryName;
        entity.LifecycleType = req.LifecycleType;
        entity.HasUsageCount = req.HasUsageCount;
        entity.HasReplaceCount = req.HasReplaceCount;
        entity.HasDuration = req.HasDuration;
        entity.AvailableOperations = req.AvailableOperations;
        entity.SortOrder = req.SortOrder;
        entity.Remark = req.Remark;
        entity.UpdatedAt = DateTime.UtcNow;

        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        { throw new BadRequestException("该资产分类已存在配置"); }
        _cache.Remove(CacheKey);
        return entity.Id;
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _db.AssetCategoryConfigs.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new NotFoundException("资产分类配置不存在");
        _db.AssetCategoryConfigs.Remove(entity);
        await _db.SaveChangesAsync();
        _cache.Remove(CacheKey);
    }

    public async Task<List<string>> GetAvailableOperationsAsync(string? categoryDictKey)
    {
        var cfg = await GetByCategoryKeyAsync(categoryDictKey ?? string.Empty);

        if (cfg is not null && !string.IsNullOrWhiteSpace(cfg.AvailableOperations))
            return cfg.AvailableOperations
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

        // 回退：默认模具完整生命周期操作集
        return new List<string>
        {
            OperationType.OnMachine, OperationType.OffMachine, OperationType.Repair,
            OperationType.ConfirmRepair, OperationType.ChangeBlade, OperationType.Scrap,
        };
    }

    private static AssetCategoryConfigDto ToDto(AssetCategoryConfig e) => new()
    {
        Id = e.Id,
        CategoryDictKey = e.CategoryDictKey,
        CategoryName = e.CategoryName,
        LifecycleType = e.LifecycleType,
        LifecycleTypeName = LifecycleType.LabelOf(e.LifecycleType),
        HasUsageCount = e.HasUsageCount,
        HasReplaceCount = e.HasReplaceCount,
        HasDuration = e.HasDuration,
        AvailableOperations = e.AvailableOperations,
        SortOrder = e.SortOrder,
        Remark = e.Remark,
    };
}
