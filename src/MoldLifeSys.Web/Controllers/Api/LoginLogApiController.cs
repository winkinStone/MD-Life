using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers.Api;

[ApiController]
[Route("api/audit")]
[Authorize]
public class LoginLogApiController : ControllerBase
{
    private readonly ILoginLogService _log;
    private readonly IExcelExporter _excel;
    private readonly ICurrentUserAccessor _user;

    public LoginLogApiController(ILoginLogService log, IExcelExporter excel, ICurrentUserAccessor user)
    {
        _log = log; _excel = excel; _user = user;
    }

    [HttpGet("login-log")]
    public async Task<ApiResult<PagedResult<LoginLogDto>>> Query(
        [FromQuery] string? account, [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo,
        [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 20)
    {
        _user.RequireAdmin();
        var p = await _log.QueryAsync(account, dateFrom, dateTo, pageIndex, pageSize);
        return ApiResult<PagedResult<LoginLogDto>>.Ok(p);
    }

    [HttpGet("login-log/export")]
    public async Task<IActionResult> Export([FromQuery] string? account, [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
    {
        _user.RequireAdmin();
        var p = await _log.QueryAsync(account, dateFrom, dateTo, 1, 50000);
        var bytes = await _excel.ExportLoginLogsAsync(p.Items);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"登录审计_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
    }
}
