using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers.Api;

[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly ICurrentUserAccessor _user;

    public AuthApiController(IAuthService auth, ICurrentUserAccessor user)
    {
        _auth = auth; _user = user;
    }

    /// <summary>登录。</summary>
    [HttpPost("login")]
    public ApiResult<LoginResponse> Login([FromBody] LoginRequest _)
    {
        throw new ForbiddenException("请通过平台登录模具寿命系统");
    }

    /// <summary>退出（前端清 Token 即可，这里仅记日志）。</summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<ApiResult> Logout([FromServices] ILoginLogService ll)
    {
        var u = _user.User ?? throw new UnauthorizedException();
        await ll.LogAsync(u.Account, "Logout", true, u.IPAddress, null);
        return ApiResult.Ok(msg: "已退出");
    }

    /// <summary>修改自己的密码。</summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<ApiResult> ChangePassword([FromBody] ChangePasswordRequest req)
    {
        var u = _user.UserIdOrThrow();
        await _auth.ChangePasswordAsync(u, req.OldPassword, req.NewPassword);
        return ApiResult.Ok(msg: "密码修改成功");
    }

    /// <summary>当前登录用户信息。</summary>
    [Authorize]
    [HttpGet("me")]
    public ApiResult Me()
    {
        var u = _user.User ?? throw new UnauthorizedException();
        return ApiResult.Ok(new
        {
            u.Id, u.Account, u.UserName, u.Role,
            RoleName = MoldLifeSys.Shared.Constants.UserRole.NameOf(u.Role),
            IsAdmin = u.IsAdmin,
            CanCreateMold = u.CanCreateMold,
        });
    }
}
