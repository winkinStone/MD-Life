using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers;

[Authorize]
public class SystemConfigController : Controller
{
    private readonly ISystemConfigService _cfg;
    private readonly ICurrentUserAccessor _user;

    public SystemConfigController(ISystemConfigService cfg, ICurrentUserAccessor user)
    {
        _cfg = cfg; _user = user;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        _user.RequireAdmin();
        var all = await _cfg.GetAllAsync();
        var biz = await _cfg.GetBusinessRulesAsync();
        var qr = await _cfg.GetQrCodeConfigAsync();
        ViewBag.All = all;
        ViewBag.Biz = biz;
        ViewBag.Qr = qr;
        return View();
    }

    [HttpPost("save-biz")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveBiz(int singleUsageLimit, int totalUsageLimit, int warningThreshold)
    {
        _user.RequireAdmin();
        try
        {
            await _cfg.SetAsync("SingleUsageLimit", singleUsageLimit.ToString(), "单次使用次数上限（万次）");
            await _cfg.SetAsync("TotalUsageLimit", totalUsageLimit.ToString(), "总使用次数上限（万次）");
            await _cfg.SetAsync("WarningThreshold", warningThreshold.ToString(), "寿命预警阈值（万次）");
            TempData["Toast"] = "业务规则已保存";
        }
        catch (AppException ex)
        {
            TempData["Toast"] = "保存失败：" + ex.Message;
        }
        return RedirectToAction("Index");
    }

    [HttpPost("save-qr")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveQr(string urlPrefix, int pixelSize, string eccLevel, string savePath)
    {
        _user.RequireAdmin();
        try
        {
            await _cfg.SetAsync("QrCodeUrlPrefix", urlPrefix, "二维码 URL 前缀");
            await _cfg.SetAsync("QrCodePixelSize", pixelSize.ToString(), "二维码像素尺寸");
            await _cfg.SetAsync("QrCodeEccLevel", eccLevel, "二维码纠错级别");
            await _cfg.SetAsync("QrCodeSavePath", savePath, "二维码本地保存路径");
            TempData["Toast"] = "二维码配置已保存";
        }
        catch (AppException ex)
        {
            TempData["Toast"] = "保存失败：" + ex.Message;
        }
        return RedirectToAction("Index");
    }
}
