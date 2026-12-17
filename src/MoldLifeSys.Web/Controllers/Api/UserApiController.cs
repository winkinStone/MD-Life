using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers.Api;

[ApiController]
[Route("api/user")]
[Authorize]
public class UserApiController : ControllerBase
{
    private readonly IUserService _userSvc;
    private readonly ICurrentUserAccessor _user;
    private readonly IExcelExporter _excel;

    public UserApiController(IUserService userSvc, ICurrentUserAccessor user, IExcelExporter excel)
    {
        _userSvc = userSvc; _user = user; _excel = excel;
    }

    [HttpGet("list")]
    public async Task<ApiResult<PagedResult<UserListItemDto>>> List(
        [FromQuery] string? keyword, [FromQuery] int? role,
        [FromQuery] bool? isEnabled, [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 20)
    {
        var p = await _userSvc.ListAsync(keyword, role, isEnabled, pageIndex, pageSize);
        return ApiResult<PagedResult<UserListItemDto>>.Ok(p);
    }

    [HttpGet("{id:int}")]
    public async Task<ApiResult<UserListItemDto?>> Get([FromRoute] int id)
    {
        var dto = await _userSvc.GetByIdAsync(id);
        return ApiResult<UserListItemDto?>.Ok(dto);
    }

    [HttpPost("save")]
    public async Task<ApiResult<UserListItemDto>> Save([FromBody] UserSaveRequest req)
    {
        _user.RequireAdmin();
        var dto = await _userSvc.SaveAsync(req);
        return ApiResult<UserListItemDto>.Ok(dto);
    }

    [HttpPost("{id:int}/delete")]
    public async Task<ApiResult> Delete([FromRoute] int id)
    {
        _user.RequireAdmin();
        await _userSvc.DeleteAsync(id);
        return ApiResult.Ok(msg: "用户已删除");
    }

    [HttpPost("reset-password")]
    public async Task<ApiResult> ResetPassword([FromBody] ResetPasswordRequest req)
    {
        _user.RequireAdmin();
        await _userSvc.ResetPasswordAsync(req.UserId, req.NewPassword);
        return ApiResult.Ok(msg: "密码已重置");
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string? keyword, [FromQuery] int? role, [FromQuery] bool? isEnabled)
    {
        _user.RequireAdmin();
        var p = await _userSvc.ListAsync(keyword, role, isEnabled, 1, 50000);
        var bytes = await _excel.ExportUsersAsync(p.Items);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"用户列表_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
    }
}
