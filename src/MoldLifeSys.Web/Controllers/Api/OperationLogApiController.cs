using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers.Api;

[ApiController]
[Route("api/oplog")]
[Authorize]
public class OperationLogApiController : ControllerBase
{
    private readonly IOperationLogService _log;
    private readonly IExcelExporter _excel;

    public OperationLogApiController(IOperationLogService log, IExcelExporter excel)
    {
        _log = log; _excel = excel;
    }

    [HttpGet("query")]
    public async Task<ApiResult<PagedResult<OperationLogDto>>> Query([FromQuery] OperationLogQueryRequest req)
        => ApiResult<PagedResult<OperationLogDto>>.Ok(await _log.QueryAsync(req));

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] OperationLogQueryRequest req)
    {
        req.PageIndex = 1; req.PageSize = Math.Min(req.PageSize == 0 ? 5000 : req.PageSize, 50000);
        var p = await _log.QueryAsync(req);
        var bytes = await _excel.ExportOperationLogsAsync(p.Items);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"操作履历_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
    }
}
