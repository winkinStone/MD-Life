using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Areas.Mobile.Controllers;

[Area("Mobile")]
[Route("mobile/account")]
public class AccountController : Controller
{
    private readonly IAuthService _auth;
    private readonly ICurrentUserAccessor _user;
    private readonly IPlatformSsoService _sso;

    public AccountController(IAuthService auth, ICurrentUserAccessor user, IPlatformSsoService sso)
    {
        _auth = auth; _user = user; _sso = sso;
    }

    /// <summary>登录页（手动退出后停留在此页，不自动跳转平台）。</summary>
    [AllowAnonymous]
    [HttpGet("login")]
    public IActionResult Login(string? returnUrl = null)
    {
        var normalizedReturnUrl = NormalizeReturnUrl(returnUrl);
        // 钉钉客户端 SSO 跳转时可能重复请求登录页；已写入登录 Cookie 后应直接回业务页。
        if (User?.Identity?.IsAuthenticated == true)
            return RedirectLocal(normalizedReturnUrl);

        return View(new LoginViewModel { ReturnUrl = normalizedReturnUrl });
    }

    /// <summary>用户主动选择钉钉登录时，按终端选择公网或内网平台单点登录。</summary>
    [AllowAnonymous]
    [HttpGet("dingtalk-login")]
    public IActionResult DingTalkLogin(string? returnUrl = null)
    {
        return Redirect(_sso.BuildPlatformLoginUrl(
            NormalizeReturnUrl(returnUrl),
            useInternalAddress: IsDesktopClient()));
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Account))
            ModelState.AddModelError(nameof(model.Account), "请输入账号");
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "请输入密码");

        if (!ModelState.IsValid)
        {
            model.ReturnUrl = NormalizeReturnUrl(model.ReturnUrl);
            return View(model);
        }

        try
        {
            var result = await _auth.LoginAsync(new LoginRequest
            {
                Account = model.Account!.Trim(),
                Password = model.Password!,
            }, _user.GetIPAddress());

            // 统一使用根路径 Cookie，并清理旧版本的 /mobile Cookie。
            Response.Cookies.Delete("mls_token", new CookieOptions { Path = "/mobile" });
            Response.Cookies.Append("mls_token", result.Token, new CookieOptions
            {
                HttpOnly = true,
                Secure = Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Path = "/",
                Expires = result.ExpiresAt,
            });
            return RedirectLocal(NormalizeReturnUrl(model.ReturnUrl));
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            model.ReturnUrl = NormalizeReturnUrl(model.ReturnUrl);
            return View(model);
        }
    }

    [Authorize]
    [HttpGet("logout")]
    public async Task<IActionResult> Logout()
    {
        // 记录登出日志
        try
        {
            var u = _user.User ?? throw new UnauthorizedException();
            var ll = HttpContext.RequestServices.GetRequiredService<ILoginLogService>();
            await ll.LogAsync(u.Account, "Logout", true, u.IPAddress, null);
        }
        catch { /* 忽略登出日志失败 */ }
        Response.Cookies.Delete("mls_token", new CookieOptions { Path = "/" });
        Response.Cookies.Delete("mls_token", new CookieOptions { Path = "/mobile" });
        TempData["Toast"] = "已退出登录，请选择钉钉登录或输入模具账号密码";
        return RedirectToAction(nameof(Login), new { returnUrl = "/mobile" });
    }

    /// <summary>手机端走公网平台；电脑浏览器和钉钉电脑端走内网平台。</summary>
    private bool IsDesktopClient()
    {
        var userAgent = Request.Headers.UserAgent.ToString();
        if (string.IsNullOrWhiteSpace(userAgent)
            || userAgent.Contains("Android", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("iPhone", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("iPad", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("iPod", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("Mobile", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("OpenHarmony", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("HarmonyOS", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("Phone", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return userAgent.Contains("Windows NT", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("Win64", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("Macintosh", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("Mac OS X", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("X11", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("Linux x86_64", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("dingtalk-win", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("webDt/PC", StringComparison.OrdinalIgnoreCase);
    }

    private string NormalizeReturnUrl(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl)
            && Url.IsLocalUrl(returnUrl)
            && !returnUrl.Contains("//", StringComparison.Ordinal)
            && returnUrl.StartsWith("/mobile", StringComparison.OrdinalIgnoreCase))
        {
            return returnUrl;
        }

        return "/mobile";
    }

    private IActionResult RedirectLocal(string returnUrl) => Redirect(NormalizeReturnUrl(returnUrl));
}

public class LoginViewModel
{
    public string? Account { get; set; }
    public string? Password { get; set; }
    public string? ReturnUrl { get; set; }
}
