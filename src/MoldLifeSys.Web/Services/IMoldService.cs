using Microsoft.EntityFrameworkCore;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Shared.Entities;
using MoldLifeSys.Shared.QrCode;
using MoldLifeSys.Shared.StateMachine;
using MoldLifeSys.Web.Common;

namespace MoldLifeSys.Web.Services;

public interface IMoldService
{
    // ============ 基础 CRUD ============
    Task<MoldDetailDto> SaveAsync(MoldSaveRequest req, CurrentUser user);
    Task<MoldDetailDto?> GetByProjectCodeAsync(string projectCode);
    Task<MoldDetailDto?> GetByIdAsync(int id);
    Task<PagedResult<MoldDetailDto>> QueryAsync(MoldQueryRequest req);

    // ============ 状态流转操作 ============
    /// <summary>上机：校验总使用次数上限、前次预警，更新状态与机台号。</summary>
    Task<MoldDetailDto> OnMachineAsync(int moldId, OnMachineRequest req, CurrentUser user);

    /// <summary>下机：累加本次使用次数到总使用次数，更新前次使用次数，状态变更为下机待维修。</summary>
    Task<MoldDetailDto> OffMachineAsync(int moldId, OffMachineRequest req, CurrentUser user);

    /// <summary>返厂/维修：按选项变更状态，Supplier/Self 增加返修次数，Store 不增。</summary>
    Task<MoldDetailDto> RepairAsync(int moldId, RepairRequest req, CurrentUser user);

    /// <summary>维修结果确认/出库：复选框必须勾选，状态变更为预备上机，重置前次使用次数。</summary>
    Task<MoldDetailDto> ConfirmRepairAsync(int moldId, ConfirmRepairRequest req, CurrentUser user);

    /// <summary>换刀（高危）：校验管理员密码，重置总/前次使用次数为 0，状态保持触发时不变。</summary>
    Task<MoldDetailDto> ChangeBladeAsync(int moldId, AdminPasswordRequest req, CurrentUser user);

    /// <summary>报废（高危）：校验管理员密码，状态变更为已报废。</summary>
    Task<MoldDetailDto> ScrapAsync(int moldId, AdminPasswordRequest req, CurrentUser user);

    /// <summary>易损件更换：不改变状态，更换次数+1，自动计算使用时长（天）。</summary>
    Task<MoldDetailDto> ReplaceAsync(int moldId, ReplaceRequest req, CurrentUser user);

    /// <summary>机台在位查询。</summary>
    Task<List<MachineInUseDto>> ListInUseByMachineAsync(string? machineNoFilter);
    Task<List<MachineInUseDto>> FindMachineByMoldAsync(string projectCode);
}

public class MoldService : IMoldService
{
    private readonly MoldLifeDbContext _db;
    private readonly IDictionaryService _dict;
    private readonly IOperationLogService _log;
    private readonly IAuthService _auth;
    private readonly ISystemConfigService _sysCfg;
    private readonly IAssetCategoryConfigService _catCfg;

    public MoldService(MoldLifeDbContext db, IDictionaryService dict,
        IOperationLogService log, IAuthService auth, ISystemConfigService sysCfg,
        IAssetCategoryConfigService catCfg)
    {
        _db = db; _dict = dict; _log = log; _auth = auth; _sysCfg = sysCfg; _catCfg = catCfg;
    }

    // ====================== 通用辅助 ======================
    private async Task<MoldDetailDto> ToDtoAsync(Mold m)
    {
        var manufMap = await _dict.GetNameMapAsync(DictTypes.Manufacturer);
        var polarMap = await _dict.GetNameMapAsync(DictTypes.Polarity);
        var catMap = await _dict.GetNameMapAsync(DictTypes.Category);
        var catKeyMap = await _dict.GetKeyMapAsync(DictTypes.Category);
        var rules = await _sysCfg.GetBusinessRulesAsync();
        var qrCfg = await _sysCfg.GetQrCodeConfigAsync();

        // 根据分类获取生命周期配置（配置表按 DictKey 关联，故用 Id -> DictKey 映射）
        string? categoryDictKey = m.CategoryId.HasValue
            && catKeyMap.TryGetValue(m.CategoryId.Value, out var ck) ? ck : null;
        var catCfg = string.IsNullOrWhiteSpace(categoryDictKey)
            ? null
            : await _catCfg.GetByCategoryKeyAsync(categoryDictKey);

        var hasUsageCount = catCfg?.HasUsageCount ?? true;
        var hasReplaceCount = catCfg?.HasReplaceCount ?? false;
        var hasDuration = catCfg?.HasDuration ?? false;
        var lifecycleType = catCfg?.LifecycleType ?? LifecycleType.MoldFull;

        var ops = StatusFlow.ListOperations(m.CurrentStatus).ToList();
        // 按分类配置过滤可用操作
        var allowedOps = await _catCfg.GetAvailableOperationsAsync(categoryDictKey);
        ops = ops.Where(o => allowedOps.Contains(o)).ToList();

        var needsWarning = hasUsageCount
            && m.LastUsageCount >= rules.WarningThreshold
            && m.CurrentStatus != MoldStatus.Scrapped;

        // 计算已使用天数（易损件）
        int? usageDays = null;
        if (hasDuration && m.InstalledAt.HasValue)
            usageDays = (int)Math.Floor((DateTime.UtcNow - m.InstalledAt.Value).TotalDays);

        return new MoldDetailDto
        {
            Id = m.Id,
            ProjectCode = m.ProjectCode,
            MoldName = m.MoldName,
            FactoryDate = m.FactoryDate,
            ManufacturerId = m.ManufacturerId,
            ManufacturerName = m.ManufacturerId.HasValue && manufMap.TryGetValue(m.ManufacturerId.Value, out var mn) ? mn : null,
            PolarityId = m.PolarityId,
            PolarityName = m.PolarityId.HasValue && polarMap.TryGetValue(m.PolarityId.Value, out var pn) ? pn : null,
            CategoryId = m.CategoryId,
            CategoryName = m.CategoryId.HasValue && catMap.TryGetValue(m.CategoryId.Value, out var cn) ? cn : null,
            CurrentStatus = m.CurrentStatus,
            CurrentStatusName = MoldStatus.NameOf(m.CurrentStatus),
            TotalUsageCount = m.TotalUsageCount,
            LastUsageCount = m.LastUsageCount,
            CurrentMachineNo = m.CurrentMachineNo,
            TotalOnMachineCount = m.TotalOnMachineCount,
            TotalOffMachineCount = m.TotalOffMachineCount,
            TotalRepairCount = m.TotalRepairCount,
            TotalReplaceCount = m.TotalReplaceCount,
            LastReplaceAt = m.LastReplaceAt,
            InstalledAt = m.InstalledAt,
            UsageDurationDays = usageDays,
            LifecycleType = lifecycleType,
            HasUsageCount = hasUsageCount,
            HasReplaceCount = hasReplaceCount,
            HasDuration = hasDuration,
            Remark = m.Remark,
            CreatedAt = m.CreatedAt,
            UpdatedAt = m.UpdatedAt,
            AllowedOperations = ops,
            NeedsWarning = needsWarning,
            QrCodeUrl = QrCodeGenerator.BuildContent(qrCfg.UrlPrefix, m.ProjectCode),
        };
    }

    private async Task<Mold> GetOrThrowAsync(int id)
    {
        var mold = await _db.Molds.AsTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted)
            ?? throw new NotFoundException("模具不存在或已删除");
        return mold;
    }

    private async Task WriteLogAsync(Mold m, string opType, int? statusFrom, int? statusTo,
        int? usageCount, string? machineNo, CurrentUser user, string? remark)
    {
        await _log.LogAsync(m.Id, m.ProjectCode, opType, statusFrom, statusTo,
            usageCount, machineNo, user.Id, user.Account, user.UserName, user.IPAddress, remark);
    }

    // ====================== 基础 CRUD ======================
    public async Task<MoldDetailDto> SaveAsync(MoldSaveRequest req, CurrentUser user)
    {
        if (!user.CanCreateMold)
            throw new ForbiddenException("仅授权账号/管理员可建档");

        Mold? mold;
        bool isCreate = true;
        var existing = await _db.Molds.AsTracking()
            .FirstOrDefaultAsync(x => x.ProjectCode == req.ProjectCode && !x.IsDeleted);
        if (existing is not null)
        {
            mold = existing;
            isCreate = false;
            mold.MoldName = req.MoldName;
            mold.FactoryDate = req.FactoryDate;
            mold.ManufacturerId = req.ManufacturerId;
            mold.PolarityId = req.PolarityId;
            mold.CategoryId = req.CategoryId;
            if (req.Remark is not null) mold.Remark = req.Remark;
            mold.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            mold = new Mold
            {
                ProjectCode = req.ProjectCode,
                MoldName = req.MoldName,
                FactoryDate = req.FactoryDate,
                ManufacturerId = req.ManufacturerId,
                PolarityId = req.PolarityId,
                CategoryId = req.CategoryId,
                CurrentStatus = MoldStatus.InStock,
                Remark = req.Remark,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };
            _db.Molds.Add(mold);
        }
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        { throw new BadRequestException("工程编号已存在"); }

        await WriteLogAsync(mold, isCreate ? OperationType.CreateMold : OperationType.UpdateMold,
            null, mold.CurrentStatus, null, null, user, isCreate ? "建档" : "修改基础信息");
        return await ToDtoAsync(mold);
    }

    public async Task<MoldDetailDto?> GetByProjectCodeAsync(string projectCode)
    {
        var m = await _db.Molds.AsTracking().FirstOrDefaultAsync(x => x.ProjectCode == projectCode && !x.IsDeleted);
        return m is null ? null : await ToDtoAsync(m);
    }

    public async Task<MoldDetailDto?> GetByIdAsync(int id)
    {
        var m = await _db.Molds.AsTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        return m is null ? null : await ToDtoAsync(m);
    }

    public async Task<PagedResult<MoldDetailDto>> QueryAsync(MoldQueryRequest req)
    {
        var q = _db.Molds.AsNoTracking().Where(x => !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(req.ProjectCode))
            q = q.Where(x => x.ProjectCode.Contains(req.ProjectCode));
        if (!string.IsNullOrWhiteSpace(req.MoldName))
            q = q.Where(x => x.MoldName.Contains(req.MoldName));
        if (req.ManufacturerId.HasValue) q = q.Where(x => x.ManufacturerId == req.ManufacturerId);
        if (req.PolarityId.HasValue) q = q.Where(x => x.PolarityId == req.PolarityId);
        if (req.CategoryId.HasValue) q = q.Where(x => x.CategoryId == req.CategoryId);
        if (req.CurrentStatus.HasValue) q = q.Where(x => x.CurrentStatus == req.CurrentStatus);
        if (req.FactoryDateFrom.HasValue) q = q.Where(x => x.FactoryDate >= req.FactoryDateFrom);
        if (req.FactoryDateTo.HasValue) q = q.Where(x => x.FactoryDate <= req.FactoryDateTo);

        var total = await q.LongCountAsync();
        var list = await q.OrderByDescending(x => x.UpdatedAt)
            .Skip((req.PageIndex - 1) * req.PageSize).Take(req.PageSize)
            .ToListAsync();

        // 逐条映射：ToDtoAsync 内部会读取字典/配置缓存，
        // 必须串行执行以避免同一 DbContext 实例上的并发查询。
        var items = new List<MoldDetailDto>(list.Count);
        foreach (var m in list)
            items.Add(await ToDtoAsync(m));

        return new PagedResult<MoldDetailDto>
        {
            PageIndex = req.PageIndex, PageSize = req.PageSize,
            Total = total, Items = items,
        };
    }

    // ====================== 上机 ======================
    public async Task<MoldDetailDto> OnMachineAsync(int moldId, OnMachineRequest req, CurrentUser user)
    {
        var m = await GetOrThrowAsync(moldId);
        if (!StatusFlow.CanExecute(m.CurrentStatus, "OnMachine"))
            throw new BadRequestException($"当前状态[{MoldStatus.NameOf(m.CurrentStatus)}]不允许执行上机操作");

        var rules = await _sysCfg.GetBusinessRulesAsync();
        if (m.TotalUsageCount >= rules.TotalUsageLimit)
            throw new BadRequestException($"模具总使用次数已达上限 {rules.TotalUsageLimit} 万次，禁止上机");

        // 校验机台号是否在字典中
        if (!string.IsNullOrWhiteSpace(req.MachineNo))
        {
            var machineList = await _dict.ListByTypeAsync(DictTypes.MachineNo);
            if (!machineList.Any(d => d.DictKey == req.MachineNo))
                throw new BadRequestException($"机台号 [{req.MachineNo}] 不在字典中，请先在字典维护中新增");
        }

        // 寿命预警校验
        if (m.LastUsageCount >= rules.WarningThreshold && !req.WarningConfirmed)
            throw new AppException(
                $"该模具前次使用已达 {m.LastUsageCount} 万次，寿命即将到期，确认上机？",
                code: 1001,  // 业务码 1001 表示需要二次确认
                data: new { needsWarning = true, lastUsageCount = m.LastUsageCount });

        var statusFrom = m.CurrentStatus;
        m.CurrentStatus = StatusFlow.OnMachineTargetStatus;
        m.CurrentMachineNo = req.MachineNo;
        m.TotalOnMachineCount += 1;
        m.InstalledAt = DateTime.UtcNow; // 记录安装/上机时间（易损件用于计算使用时长）
        m.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await WriteLogAsync(m, OperationType.OnMachine, statusFrom, m.CurrentStatus,
            null, req.MachineNo, user, req.Remark);
        return await ToDtoAsync(m);
    }

    // ====================== 下机 ======================
    public async Task<MoldDetailDto> OffMachineAsync(int moldId, OffMachineRequest req, CurrentUser user)
    {
        var rules = await _sysCfg.GetBusinessRulesAsync();
        if (req.UsageCount > rules.SingleUsageLimit)
            throw new BadRequestException($"单次使用次数不能超过 {rules.SingleUsageLimit} 万次");
        if (req.UsageCount < 0) throw new BadRequestException("使用次数不能为负数");
        if (string.IsNullOrWhiteSpace(req.Reason)) throw new BadRequestException("下机原因为必填项");

        var m = await GetOrThrowAsync(moldId);
        if (!StatusFlow.CanExecute(m.CurrentStatus, "OffMachine"))
            throw new BadRequestException($"当前状态[{MoldStatus.NameOf(m.CurrentStatus)}]不允许执行下机操作");
        if (m.CurrentStatus != MoldStatus.InUse)
            throw new BadRequestException("仅「上机使用中」状态可下机");

        var statusFrom = m.CurrentStatus;
        m.TotalUsageCount += req.UsageCount;     // 总使用次数累加
        m.LastUsageCount = req.UsageCount;       // 前次使用次数更新为本次
        m.TotalOffMachineCount += 1;
        m.CurrentMachineNo = null;
        m.CurrentStatus = StatusFlow.OffMachineTargetStatus;
        m.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var remark = req.Reason;
        if (!string.IsNullOrWhiteSpace(req.ReasonKey)) remark = $"[{req.ReasonKey}] {req.Reason}";
        if (!string.IsNullOrWhiteSpace(req.Remark)) remark += " | " + req.Remark;

        await WriteLogAsync(m, OperationType.OffMachine, statusFrom, m.CurrentStatus,
            req.UsageCount, req.MachineNo ?? m.CurrentMachineNo, user, remark);
        return await ToDtoAsync(m);
    }

    // ====================== 返厂/维修 ======================
    public async Task<MoldDetailDto> RepairAsync(int moldId, RepairRequest req, CurrentUser user)
    {
        if (string.IsNullOrWhiteSpace(req.OptionKey))
            throw new BadRequestException("维修选项不能为空");

        var m = await GetOrThrowAsync(moldId);
        if (!StatusFlow.CanExecute(m.CurrentStatus, "Repair"))
            throw new BadRequestException($"当前状态[{MoldStatus.NameOf(m.CurrentStatus)}]不允许执行返厂/维修操作");

        int targetStatus;
        try { targetStatus = StatusFlow.RepairTargetStatus(req.OptionKey); }
        catch (ArgumentException) { throw new BadRequestException($"未知维修选项：{req.OptionKey}"); }

        var statusFrom = m.CurrentStatus;
        if (StatusFlow.RepairIncreasesCount(req.OptionKey))
            m.TotalRepairCount += 1;
        m.CurrentStatus = targetStatus;
        m.CurrentMachineNo = null;
        m.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await WriteLogAsync(m, OperationType.Repair, statusFrom, m.CurrentStatus,
            null, null, user, $"[{req.OptionKey}] {req.Remark}");
        return await ToDtoAsync(m);
    }

    // ====================== 维修结果确认/出库 ======================
    public async Task<MoldDetailDto> ConfirmRepairAsync(int moldId, ConfirmRepairRequest req, CurrentUser user)
    {
        // 库存状态下"出库"也走该接口：复选框可忽略，状态变更一致
        var m = await GetOrThrowAsync(moldId);
        if (!StatusFlow.CanExecute(m.CurrentStatus, "ConfirmRepair"))
            throw new BadRequestException($"当前状态[{MoldStatus.NameOf(m.CurrentStatus)}]不允许执行维修结果确认/出库操作");

        // 维修类状态（返厂/自主维修）必须勾选两个复选框；库存出库可忽略
        if (StatusFlow.IsRepairLikeState(m.CurrentStatus) && m.CurrentStatus != MoldStatus.InStock)
        {
            if (!req.ToolIntact || !req.MoldShapeGood)
                throw new BadRequestException("维修结果确认需勾选「刀具完好」与「模组外型良好」");
        }

        var statusFrom = m.CurrentStatus;
        m.CurrentStatus = StatusFlow.ConfirmRepairTargetStatus;  // 预备上机
        m.LastUsageCount = 0;                                    // 重置前次使用次数
        m.CurrentMachineNo = null;
        m.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await WriteLogAsync(m, OperationType.ConfirmRepair, statusFrom, m.CurrentStatus,
            null, null, user, req.Remark ?? (m.CurrentStatus == MoldStatus.InStock ? "出库" : "维修结果确认"));
        return await ToDtoAsync(m);
    }

    // ====================== 换刀（高危）======================
    public async Task<MoldDetailDto> ChangeBladeAsync(int moldId, AdminPasswordRequest req, CurrentUser user)
    {
        // 校验管理员密码
        await _auth.VerifyAdminPasswordAsync(user.Id, req.Password);

        var m = await GetOrThrowAsync(moldId);
        if (!StatusFlow.CanExecute(m.CurrentStatus, "ChangeBlade"))
            throw new BadRequestException($"当前状态[{MoldStatus.NameOf(m.CurrentStatus)}]不允许执行换刀操作");

        var statusFrom = m.CurrentStatus;
        // 换刀：重置总/前次使用次数为 0，状态保持触发时状态
        m.TotalUsageCount = 0;
        m.LastUsageCount = 0;
        m.CurrentStatus = StatusFlow.ChangeBladeTargetStatus(m.CurrentStatus);
        m.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await WriteLogAsync(m, OperationType.ChangeBlade, statusFrom, m.CurrentStatus,
            null, null, user, req.Remark ?? "换刀重置次数");
        return await ToDtoAsync(m);
    }

    // ====================== 报废（高危）======================
    public async Task<MoldDetailDto> ScrapAsync(int moldId, AdminPasswordRequest req, CurrentUser user)
    {
        // 校验管理员密码
        await _auth.VerifyAdminPasswordAsync(user.Id, req.Password);

        var m = await GetOrThrowAsync(moldId);
        if (!StatusFlow.CanExecute(m.CurrentStatus, "Scrap"))
            throw new BadRequestException($"当前状态[{MoldStatus.NameOf(m.CurrentStatus)}]不允许执行报废操作");

        var statusFrom = m.CurrentStatus;
        m.CurrentStatus = StatusFlow.ScrapTargetStatus;
        m.CurrentMachineNo = null;
        m.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await WriteLogAsync(m, OperationType.Scrap, statusFrom, m.CurrentStatus,
            null, null, user, req.Remark ?? "报废");
        return await ToDtoAsync(m);
    }

    // ====================== 易损件更换 ======================
    public async Task<MoldDetailDto> ReplaceAsync(int moldId, ReplaceRequest req, CurrentUser user)
    {
        var m = await GetOrThrowAsync(moldId);

        // 仅「上机使用中」状态可执行更换
        if (m.CurrentStatus != MoldStatus.InUse)
            throw new BadRequestException($"当前状态[{MoldStatus.NameOf(m.CurrentStatus)}]不允许执行更换操作，请先安装/上机");

        // 校验分类是否支持更换
        var catKeyMap = await _dict.GetKeyMapAsync(DictTypes.Category);
        var categoryDictKey = m.CategoryId.HasValue
            && catKeyMap.TryGetValue(m.CategoryId.Value, out var ck) ? ck : null;
        var catCfg = string.IsNullOrWhiteSpace(categoryDictKey)
            ? null
            : await _catCfg.GetByCategoryKeyAsync(categoryDictKey);

        if (catCfg is null || !catCfg.HasReplaceCount)
            throw new BadRequestException("该资产分类不支持更换操作");

        var replaceCount = req.ReplaceCount <= 0 ? 1 : req.ReplaceCount;

        // 计算使用时长（天）：从上次安装/更换到现在
        int? usageDays = null;
        var baseTime = m.LastReplaceAt ?? m.InstalledAt;
        if (baseTime.HasValue)
            usageDays = Math.Max(0, (int)Math.Floor((DateTime.UtcNow - baseTime.Value).TotalDays));

        var statusFrom = m.CurrentStatus;
        m.TotalReplaceCount += replaceCount;
        m.LastReplaceAt = DateTime.UtcNow;
        m.InstalledAt = DateTime.UtcNow; // 更换后重新计时
        m.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _log.LogAsync(m.Id, m.ProjectCode, OperationType.Replace,
            statusFrom, m.CurrentStatus, null, m.CurrentMachineNo,
            user.Id, user.Account, user.UserName, user.IPAddress, req.Remark,
            replaceCount: replaceCount, usageDurationDays: usageDays);
        return await ToDtoAsync(m);
    }

    // ====================== 机台在位 ======================
    public async Task<List<MachineInUseDto>> ListInUseByMachineAsync(string? machineNoFilter)
    {
        var q = _db.Molds.AsNoTracking()
            .Where(x => !x.IsDeleted && x.CurrentStatus == MoldStatus.InUse && x.CurrentMachineNo != null);
        if (!string.IsNullOrWhiteSpace(machineNoFilter))
            q = q.Where(x => x.CurrentMachineNo == machineNoFilter);

        var list = await q.ToListAsync();
        var result = new List<MachineInUseDto>();
        foreach (var m in list)
        {
            // 取最近一次上机操作时间
            var lastOn = await _db.OperationLogs.AsNoTracking()
                .Where(x => x.MoldId == m.Id && x.OperationType == OperationType.OnMachine)
                .OrderByDescending(x => x.OperatedAt)
                .Select(x => (DateTime?)x.OperatedAt)
                .FirstOrDefaultAsync();
            result.Add(new MachineInUseDto
            {
                MachineNo = m.CurrentMachineNo!,
                MoldId = m.Id,
                ProjectCode = m.ProjectCode,
                MoldName = m.MoldName,
                OnMachineTime = lastOn,
                TotalUsageCount = m.TotalUsageCount,
            });
        }
        return result;
    }

    public async Task<List<MachineInUseDto>> FindMachineByMoldAsync(string projectCode)
    {
        var m = await _db.Molds.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ProjectCode == projectCode && !x.IsDeleted);
        if (m is null || m.CurrentStatus != MoldStatus.InUse || string.IsNullOrEmpty(m.CurrentMachineNo))
            return new();

        var lastOn = await _db.OperationLogs.AsNoTracking()
            .Where(x => x.MoldId == m.Id && x.OperationType == OperationType.OnMachine)
            .OrderByDescending(x => x.OperatedAt)
            .Select(x => (DateTime?)x.OperatedAt)
            .FirstOrDefaultAsync();

        return new List<MachineInUseDto>
        {
            new() {
                MachineNo = m.CurrentMachineNo!,
                MoldId = m.Id, ProjectCode = m.ProjectCode, MoldName = m.MoldName,
                OnMachineTime = lastOn, TotalUsageCount = m.TotalUsageCount,
            }
        };
    }
}
