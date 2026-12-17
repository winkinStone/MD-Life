using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers;

[Authorize]
public class OperationLogController : Controller
{
    private readonly IOperationLogService _log;
    private readonly IExcelExporter _excel;

    public OperationLogController(IOperationLogService log, IExcelExporter excel)
    {
        _log = log; _excel = excel;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] OperationLogQueryRequest req,
        int pageIndex = 1, int pageSize = 50)
    {
        if (req == null) req = new OperationLogQueryRequest();
        req.PageIndex = pageIndex <= 0 ? 1 : pageIndex;
        req.PageSize = pageSize <= 0 ? 50 : Math.Min(pageSize, 500);

        var p = await _log.QueryAsync(req);
        ViewBag.Query = req;
        return View(p);
    }

    [HttpGet("operationlog/export")]
    public async Task<IActionResult> Export([FromQuery] OperationLogQueryRequest req)
    {
        if (req == null) req = new OperationLogQueryRequest();
        req.PageIndex = 1;
        req.PageSize = 50000;
        var p = await _log.QueryAsync(req);
        var bytes = await _excel.ExportOperationLogsAsync(p.Items);
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"模具履历_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
    }
}
