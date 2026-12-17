using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Areas.Mobile.Controllers;

[Area("Mobile")]
[Route("mobile")]
public class PlatformSsoController : Controller
{
    private readonly IPlatformSsoService _sso;
    private readonly ICurrentUserAccessor _currentUser;

    public PlatformSsoController(IPlatformSsoService sso, ICurrentUserAccessor currentUser)
    {
        _sso = sso;
        _currentUser = currentUser;
    }

    [AllowAnonymous]
    [HttpGet("sso")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Login(string? ticket)
    {
        if (string.IsNullOrWhiteSpace(ticket))
            return Redirect(_sso.BuildPlatformLoginUrl("/mobile"));

        try
        {
            var result = await _sso.LoginAsync(ticket, _currentUser.GetIPAddress());
            // 清理旧版本未指定 Path 时可能留下的 /mobile Cookie，统一使用根路径 Cookie。
            Response.Cookies.Delete("mls_token", new CookieOptions { Path = "/mobile" });
            Response.Cookies.Append("mls_token", result.Login.Token, new CookieOptions
            {
                HttpOnly = true,
                Secure = Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Path = "/",
                Expires = result.Login.ExpiresAt,
            });
            Response.Headers.CacheControl = "no-store";
            Response.Headers["Referrer-Policy"] = "no-referrer";
            return LocalRedirect(result.ReturnUrl);
        }
        catch (AppException ex)
        {
            Response.Headers.CacheControl = "no-store";
            return StatusCode(ex.Code, "平台单点登录失败：" + ex.Message);
        }
    }
}
