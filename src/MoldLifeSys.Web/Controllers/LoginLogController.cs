using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers;

[Authorize]
public class LoginLogController : Controller
{
    private readonly ILoginLogService _log;
    private readonly IExcelExporter _excel;

    public LoginLogController(ILoginLogService log, IExcelExporter excel)
    {
        _log = log; _excel = excel;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? account, DateTime? dateFrom, DateTime? dateTo,
        int pageIndex = 1, int pageSize = 50)
    {
        var p = await _log.QueryAsync(account, dateFrom, dateTo, pageIndex, pageSize);
        ViewBag.Account = account;
        ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
        ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");
        return View(p);
    }

    [HttpGet("loginlog/export")]
    public async Task<IActionResult> Export(string? account, DateTime? dateFrom, DateTime? dateTo)
    {
        var p = await _log.QueryAsync(account, dateFrom, dateTo, 1, 50000);
        var bytes = await _excel.ExportLoginLogsAsync(p.Items);
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"登录审计_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
    }
}
