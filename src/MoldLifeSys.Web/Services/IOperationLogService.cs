using Microsoft.EntityFrameworkCore;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Shared.Entities;
using MoldLifeSys.Web.Common;

namespace MoldLifeSys.Web.Services;

public interface IOperationLogService
{
    Task LogAsync(int? moldId, string? projectCode, string operationType,
        int? statusFrom, int? statusTo, int? usageCount, string? machineNo,
        int? operatorId, string? operatorAccount, string? operatorName,
        string? ipAddress, string? remark,
        int? replaceCount = null, int? usageDurationDays = null);

    Task LogAsync(string operationType, string? projectCode, string? remark, CurrentUser? user);
    Task<PagedResult<OperationLogDto>> QueryAsync(OperationLogQueryRequest req);
}

public class OperationLogService : IOperationLogService
{
    private readonly MoldLifeDbContext _db;
    public OperationLogService(MoldLifeDbContext db) => _db = db;

    public async Task LogAsync(int? moldId, string? projectCode, string operationType,
        int? statusFrom, int? statusTo, int? usageCount, string? machineNo,
        int? operatorId, string? operatorAccount, string? operatorName,
        string? ipAddress, string? remark,
        int? replaceCount = null, int? usageDurationDays = null)
    {
        _db.OperationLogs.Add(new OperationLog
        {
            MoldId = moldId,
            ProjectCode = projectCode,
            OperationType = operationType,
            StatusFrom = statusFrom,
            StatusTo = statusTo,
            UsageCount = usageCount,
            ReplaceCount = replaceCount,
            UsageDurationDays = usageDurationDays,
            MachineNo = machineNo,
            OperatorId = operatorId,
            OperatorAccount = operatorAccount,
            OperatorName = operatorName,
            IPAddress = ipAddress,
            Remark = remark,
            OperatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync();
    }

    public async Task LogAsync(string operationType, string? projectCode, string? remark, CurrentUser? user)
    {
        await LogAsync(null, projectCode, operationType, null, null, null, null,
            user?.Id, user?.Account, user?.UserName, user?.IPAddress, remark);
    }

    public async Task<PagedResult<OperationLogDto>> QueryAsync(OperationLogQueryRequest req)
    {
        var q = _db.OperationLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(req.ProjectCode))
            q = q.Where(x => x.ProjectCode == req.ProjectCode);
        if (req.DateFrom.HasValue)
            q = q.Where(x => x.OperatedAt >= req.DateFrom.Value);
        if (req.DateTo.HasValue)
            q = q.Where(x => x.OperatedAt <= req.DateTo.Value.AddDays(1));
        if (!string.IsNullOrWhiteSpace(req.OperationType))
            q = q.Where(x => x.OperationType == req.OperationType);

        var total = await q.LongCountAsync();
        var items = await q.OrderByDescending(x => x.OperatedAt)
            .Skip((req.PageIndex - 1) * req.PageSize)
            .Take(req.PageSize)
            .Select(x => new OperationLogDto
            {
                Id = x.Id,
                MoldId = x.MoldId,
                ProjectCode = x.ProjectCode,
                OperationType = x.OperationType,
                OperationTypeName = OperationType.LabelOf(x.OperationType),
                StatusFrom = x.StatusFrom,
                StatusFromName = x.StatusFrom.HasValue ? MoldStatus.NameOf(x.StatusFrom.Value) : null,
                StatusTo = x.StatusTo,
                StatusToName = x.StatusTo.HasValue ? MoldStatus.NameOf(x.StatusTo.Value) : null,
                UsageCount = x.UsageCount,
                ReplaceCount = x.ReplaceCount,
                UsageDurationDays = x.UsageDurationDays,
                MachineNo = x.MachineNo,
                OperatorId = x.OperatorId,
                OperatorAccount = x.OperatorAccount,
                OperatorName = x.OperatorName,
                IPAddress = x.IPAddress,
                Remark = x.Remark,
                OperatedAt = x.OperatedAt,
            })
            .ToListAsync();

        return new PagedResult<OperationLogDto>
        {
            PageIndex = req.PageIndex,
            PageSize = req.PageSize,
            Total = total,
            Items = items,
        };
    }
}
