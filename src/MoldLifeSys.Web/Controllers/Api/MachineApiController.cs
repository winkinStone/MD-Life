using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers.Api;

[ApiController]
[Route("api/machine")]
[Authorize]
public class MachineApiController : ControllerBase
{
    private readonly IMachineService _m;
    private readonly IExcelExporter _excel;
    public MachineApiController(IMachineService m, IExcelExporter excel) { _m = m; _excel = excel; }

    [HttpGet("in-use")]
    public async Task<ApiResult<List<MachineInUseDto>>> ListInUse([FromQuery] string? machineNo)
        => ApiResult<List<MachineInUseDto>>.Ok(await _m.ListInUseAsync(machineNo));

    [HttpGet("by-mold/{code}")]
    public async Task<ApiResult<List<MachineInUseDto>>> FindByMold([FromRoute] string code)
        => ApiResult<List<MachineInUseDto>>.Ok(await _m.FindByMoldAsync(code));

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string? machineNo)
    {
        var list = await _m.ListInUseAsync(machineNo);
        var bytes = await _excel.ExportMachineInUseAsync(list);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"机台在位_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
    }
}
