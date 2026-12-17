using Microsoft.EntityFrameworkCore;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Shared.Entities;

namespace MoldLifeSys.Web.Services;

public interface ILoginLogService
{
    Task LogAsync(string account, string loginType, bool success, string? ip, string? remark);
    Task<PagedResult<LoginLogDto>> QueryAsync(string? account, DateTime? dateFrom, DateTime? dateTo,
        int pageIndex, int pageSize);
}

public class LoginLogService : ILoginLogService
{
    private readonly MoldLifeDbContext _db;
    public LoginLogService(MoldLifeDbContext db) => _db = db;

    public async Task LogAsync(string account, string loginType, bool success, string? ip, string? remark)
    {
        _db.LoginLogs.Add(new LoginLog
        {
            Account = account,
            LoginType = loginType,
            IsSuccess = success,
            IPAddress = ip,
            Remark = remark,
            OperatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync();
    }

    public async Task<PagedResult<LoginLogDto>> QueryAsync(string? account, DateTime? dateFrom, DateTime? dateTo,
        int pageIndex, int pageSize)
    {
        var q = _db.LoginLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(account))
            q = q.Where(x => x.Account.Contains(account));
        if (dateFrom.HasValue)
            q = q.Where(x => x.OperatedAt >= dateFrom.Value);
        if (dateTo.HasValue)
            q = q.Where(x => x.OperatedAt <= dateTo.Value.AddDays(1));

        var total = await q.LongCountAsync();
        var items = await q.OrderByDescending(x => x.OperatedAt)
            .Skip((pageIndex - 1) * pageSize).Take(pageSize)
            .Select(x => new LoginLogDto
            {
                Id = x.Id,
                Account = x.Account,
                LoginType = x.LoginType,
                IsSuccess = x.IsSuccess,
                IPAddress = x.IPAddress,
                Remark = x.Remark,
                OperatedAt = x.OperatedAt,
            }).ToListAsync();
        return new PagedResult<LoginLogDto>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            Total = total,
            Items = items,
        };
    }
}
