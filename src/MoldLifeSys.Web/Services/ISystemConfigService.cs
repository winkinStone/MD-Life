using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Shared.Entities;
using MoldLifeSys.Web.Configuration;

namespace MoldLifeSys.Web.Services;

public interface ISystemConfigService
{
    Task<string?> GetAsync(string key);
    Task<string?> GetAsync(string key, string? defaultValue);
    Task<int> GetIntAsync(string key, int defaultValue);
    Task SetAsync(string key, string? value, string? remark = null);
    Task<Dictionary<string, string>> GetAllAsync();
    /// <summary>获取业务规则（合并 appsettings 默认值与数据库覆盖值）。</summary>
    Task<BusinessRuleValues> GetBusinessRulesAsync();
    Task<QrCodeValues> GetQrCodeConfigAsync();
}

public class BusinessRuleValues
{
    public int SingleUsageLimit { get; set; } = BusinessRules.SingleUsageLimit;
    public int TotalUsageLimit { get; set; } = BusinessRules.TotalUsageLimit;
    public int WarningThreshold { get; set; } = BusinessRules.WarningThreshold;
}

public class QrCodeValues
{
    public string UrlPrefix { get; set; } = BusinessRules.DefaultQrCodeUrlPrefix;
    public int PixelSize { get; set; } = BusinessRules.DefaultQrCodePixelSize;
    public string EccLevel { get; set; } = BusinessRules.DefaultQrCodeEccLevel;
    public string SavePath { get; set; } = BusinessRules.DefaultQrCodeSavePath;
}

public class SystemConfigService : ISystemConfigService
{
    private readonly MoldLifeDbContext _db;
    private readonly IMemoryCache _cache;
    private readonly IOptionsSnapshot<BusinessRuleOptions> _bizOpts;
    private readonly IOptionsSnapshot<QrCodeOptions> _qrOpts;

    public SystemConfigService(MoldLifeDbContext db, IMemoryCache cache,
        IOptionsSnapshot<BusinessRuleOptions> bizOpts, IOptionsSnapshot<QrCodeOptions> qrOpts)
    {
        _db = db; _cache = cache;
        _bizOpts = bizOpts; _qrOpts = qrOpts;
    }

    public async Task<string?> GetAsync(string key) => await GetAsync(key, null);

    public async Task<string?> GetAsync(string key, string? defaultValue)
    {
        var cacheKey = $"syscfg_{key}";
        if (!_cache.TryGetValue<string?>(cacheKey, out var value))
        {
            var entity = await _db.SystemConfigs.AsNoTracking().FirstOrDefaultAsync(x => x.ConfigKey == key);
            value = entity?.ConfigValue;
            _cache.Set(cacheKey, value, TimeSpan.FromMinutes(5));
        }
        return value ?? defaultValue;
    }

    public async Task<int> GetIntAsync(string key, int defaultValue)
    {
        var v = await GetAsync(key);
        return int.TryParse(v, out var i) ? i : defaultValue;
    }

    public async Task SetAsync(string key, string? value, string? remark = null)
    {
        var entity = await _db.SystemConfigs.FirstOrDefaultAsync(x => x.ConfigKey == key);
        if (entity is null)
        {
            _db.SystemConfigs.Add(new SystemConfig
            {
                ConfigKey = key, ConfigValue = value, Remark = remark,
                UpdatedAt = DateTime.UtcNow,
            });
        }
        else
        {
            entity.ConfigValue = value;
            if (remark is not null) entity.Remark = remark;
            entity.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
        _cache.Remove($"syscfg_{key}");
    }

    public async Task<Dictionary<string, string>> GetAllAsync()
    {
        var list = await _db.SystemConfigs.AsNoTracking().ToListAsync();
        return list.ToDictionary(x => x.ConfigKey, x => x.ConfigValue ?? string.Empty);
    }

    public async Task<BusinessRuleValues> GetBusinessRulesAsync()
    {
        var cfg = _bizOpts.Value;
        return new BusinessRuleValues
        {
            SingleUsageLimit  = await GetIntAsync("SingleUsageLimit", cfg.SingleUsageLimit),
            TotalUsageLimit   = await GetIntAsync("TotalUsageLimit", cfg.TotalUsageLimit),
            WarningThreshold  = await GetIntAsync("WarningThreshold", cfg.WarningThreshold),
        };
    }

    public async Task<QrCodeValues> GetQrCodeConfigAsync()
    {
        var cfg = _qrOpts.Value;
        return new QrCodeValues
        {
            UrlPrefix = await GetAsync("QrCodeUrlPrefix", cfg.UrlPrefix) ?? cfg.UrlPrefix,
            PixelSize = await GetIntAsync("QrCodePixelSize", cfg.PixelSize),
            EccLevel  = await GetAsync("QrCodeEccLevel", cfg.EccLevel) ?? cfg.EccLevel,
            SavePath  = await GetAsync("QrCodeSavePath", cfg.SavePath) ?? cfg.SavePath,
        };
    }
}
