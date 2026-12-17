using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Areas.Mobile.Controllers;

[Area("Mobile")]
[Route("mobile")]
public class HomeController : Controller
{
    private readonly MoldLifeDbContext _db;

    public HomeController(MoldLifeDbContext db) { _db = db; }

    /// <summary>主页（钉钉扫码跳转 / 主页扫码入口）。</summary>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Index(string? code = null, string? token = null)
    {
        // 钉钉跳转可能把 token 放在 URL，无需处理（中间件已读取）
        // 若 URL 中带 code，直接跳转到详情页
        if (!string.IsNullOrWhiteSpace(code))
            return RedirectToAction("Detail", "Mold", new { area = "Mobile", code });

        // 已登录则显示主页（扫码 + 最近操作模具）
        if (User?.Identity?.IsAuthenticated == true)
            return View();

        // 未登录跳转到登录页
        return RedirectToAction("Login", "Account", new { area = "Mobile", returnUrl = "/mobile" });
    }

    [Authorize]
    [HttpGet("privacy")]
    public IActionResult Privacy() => View();
}
