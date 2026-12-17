using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers;

[Route("[controller]")]
public class AccountController : Controller
{
    private readonly IAuthService _auth;
    private readonly ICurrentUserAccessor _user;
    private readonly IPlatformSsoService _sso;

    public AccountController(IAuthService auth, ICurrentUserAccessor user, IPlatformSsoService sso)
    {
        _auth = auth; _user = user; _sso = sso;
    }

    [AllowAnonymous]
    [HttpGet("login")]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = NormalizeReturnUrl(returnUrl) });
    }

    /// <summary>电脑端用户主动选择钉钉登录时，转到内网平台。</summary>
    [AllowAnonymous]
    [HttpGet("dingtalk-login")]
    public IActionResult DingTalkLogin(string? returnUrl = null)
    {
        return Redirect(_sso.BuildPlatformLoginUrl(NormalizeReturnUrl(returnUrl), useInternalAddress: true));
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
        try
        {
            var u = _user.User ?? throw new UnauthorizedException();
            var ll = HttpContext.RequestServices.GetRequiredService<ILoginLogService>();
            await ll.LogAsync(u.Account, "Logout", true, u.IPAddress, null);
        }
        catch { /* 忽略 */ }
        Response.Cookies.Delete("mls_token", new CookieOptions { Path = "/" });
        Response.Cookies.Delete("mls_token", new CookieOptions { Path = "/mobile" });
        TempData["Toast"] = "已退出登录，请选择钉钉登录或输入模具账号密码";
        return RedirectToAction(nameof(Login), new { returnUrl = "/" });
    }

    [Authorize]
    [HttpGet("change-password")]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize]
    [HttpPost("change-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var uid = _user.UserIdOrThrow();
            await _auth.ChangePasswordAsync(uid, model.OldPassword ?? string.Empty, model.NewPassword ?? string.Empty);
            TempData["Toast"] = "密码修改成功，请重新登录";
            Response.Cookies.Delete("mls_token", new CookieOptions { Path = "/" });
            Response.Cookies.Delete("mls_token", new CookieOptions { Path = "/mobile" });
            return RedirectToAction(nameof(Login));
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    private string NormalizeReturnUrl(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl)
            && Url.IsLocalUrl(returnUrl)
            && !returnUrl.Contains("//", StringComparison.Ordinal))
        {
            return returnUrl;
        }

        return "/";
    }

    private IActionResult RedirectLocal(string returnUrl) => Redirect(NormalizeReturnUrl(returnUrl));
}

public class LoginViewModel
{
    public string? Account { get; set; }
    public string? Password { get; set; }
    public string? Captcha { get; set; }
    public string? ReturnUrl { get; set; }
}

public class ChangePasswordViewModel
{
    public string? OldPassword { get; set; }
    public string? NewPassword { get; set; }
    public string? ConfirmPassword { get; set; }
}
