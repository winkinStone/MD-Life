using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers.Api;

[ApiController]
[Route("api/mold")]
[Authorize]
public class MoldApiController : ControllerBase
{
    private readonly IMoldService _mold;
    private readonly ICurrentUserAccessor _user;
    private readonly IExcelExporter _excel;

    public MoldApiController(IMoldService mold, ICurrentUserAccessor user, IExcelExporter excel)
    {
        _mold = mold; _user = user; _excel = excel;
    }

    // ============ 基础 CRUD ============
    [HttpPost("save")]
    public async Task<ApiResult<MoldDetailDto>> Save([FromBody] MoldSaveRequest req)
    {
        var u = _user.User ?? throw new UnauthorizedException();
        var dto = await _mold.SaveAsync(req, u);
        return ApiResult<MoldDetailDto>.Ok(dto);
    }

    [HttpGet("by-code/{code}")]
    public async Task<ApiResult<MoldDetailDto?>> GetByCode([FromRoute] string code)
    {
        var dto = await _mold.GetByProjectCodeAsync(code);
        return ApiResult<MoldDetailDto?>.Ok(dto, msg: dto is null ? "未找到模具" : "操作成功");
    }

    [HttpGet("{id:int}")]
    public async Task<ApiResult<MoldDetailDto?>> GetById([FromRoute] int id)
    {
        var dto = await _mold.GetByIdAsync(id);
        return ApiResult<MoldDetailDto?>.Ok(dto, msg: dto is null ? "未找到模具" : "操作成功");
    }

    [HttpGet("query")]
    public async Task<ApiResult<PagedResult<MoldDetailDto>>> Query([FromQuery] MoldQueryRequest req)
    {
        var p = await _mold.QueryAsync(req);
        return ApiResult<PagedResult<MoldDetailDto>>.Ok(p);
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] MoldQueryRequest req)
    {
        // 取较大页以便导出（最大 50000 行）
        req.PageIndex = 1; req.PageSize = Math.Min(req.PageSize == 0 ? 5000 : req.PageSize, 50000);
        var p = await _mold.QueryAsync(req);
        var bytes = await _excel.ExportMoldsAsync(p.Items);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"模具列表_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
    }

    // ============ 状态流转操作 ============
    [HttpPost("{id:int}/on-machine")]
    public async Task<ApiResult<MoldDetailDto>> OnMachine([FromRoute] int id, [FromBody] OnMachineRequest req)
    {
        var u = _user.User ?? throw new UnauthorizedException();
        var dto = await _mold.OnMachineAsync(id, req, u);
        return ApiResult<MoldDetailDto>.Ok(dto);
    }

    [HttpPost("{id:int}/off-machine")]
    public async Task<ApiResult<MoldDetailDto>> OffMachine([FromRoute] int id, [FromBody] OffMachineRequest req)
    {
        var u = _user.User ?? throw new UnauthorizedException();
        var dto = await _mold.OffMachineAsync(id, req, u);
        return ApiResult<MoldDetailDto>.Ok(dto);
    }

    [HttpPost("{id:int}/repair")]
    public async Task<ApiResult<MoldDetailDto>> Repair([FromRoute] int id, [FromBody] RepairRequest req)
    {
        var u = _user.User ?? throw new UnauthorizedException();
        var dto = await _mold.RepairAsync(id, req, u);
        return ApiResult<MoldDetailDto>.Ok(dto);
    }

    [HttpPost("{id:int}/confirm-repair")]
    public async Task<ApiResult<MoldDetailDto>> ConfirmRepair([FromRoute] int id, [FromBody] ConfirmRepairRequest req)
    {
        var u = _user.User ?? throw new UnauthorizedException();
        var dto = await _mold.ConfirmRepairAsync(id, req, u);
        return ApiResult<MoldDetailDto>.Ok(dto);
    }

    [HttpPost("{id:int}/change-blade")]
    public async Task<ApiResult<MoldDetailDto>> ChangeBlade([FromRoute] int id, [FromBody] AdminPasswordRequest req)
    {
        var u = _user.User ?? throw new UnauthorizedException();
        var dto = await _mold.ChangeBladeAsync(id, req, u);
        return ApiResult<MoldDetailDto>.Ok(dto);
    }

    [HttpPost("{id:int}/scrap")]
    public async Task<ApiResult<MoldDetailDto>> Scrap([FromRoute] int id, [FromBody] AdminPasswordRequest req)
    {
        var u = _user.User ?? throw new UnauthorizedException();
        var dto = await _mold.ScrapAsync(id, req, u);
        return ApiResult<MoldDetailDto>.Ok(dto);
    }

    // ============ 易损件更换 ============
    [HttpPost("{id:int}/replace")]
    public async Task<ApiResult<MoldDetailDto>> Replace([FromRoute] int id, [FromBody] ReplaceRequest req)
    {
        var u = _user.User ?? throw new UnauthorizedException();
        var dto = await _mold.ReplaceAsync(id, req, u);
        return ApiResult<MoldDetailDto>.Ok(dto);
    }

    // ============ 机台在位 ============
    [HttpGet("machine-in-use")]
    public async Task<ApiResult<List<MachineInUseDto>>> ListInUse([FromQuery] string? machineNo)
    {
        var list = await _mold.ListInUseByMachineAsync(machineNo);
        return ApiResult<List<MachineInUseDto>>.Ok(list);
    }

    [HttpGet("machine-by-mold/{code}")]
    public async Task<ApiResult<List<MachineInUseDto>>> FindMachineByMold([FromRoute] string code)
    {
        var list = await _mold.FindMachineByMoldAsync(code);
        return ApiResult<List<MachineInUseDto>>.Ok(list);
    }
}

// 兼容 ApiResult<T> 静态方法名 Ok 的辅助（修正泛型与基础类型 Ok 同名问题）
public static class ApiResultExtensions
{
    public static ApiResult<T> Ok<T>(T? data, string msg = "操作成功") => ApiResult<T>.Ok(data, msg);
}
