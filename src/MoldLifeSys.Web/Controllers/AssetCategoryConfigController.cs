using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers;

[Authorize]
[Route("[controller]")]
public class AssetCategoryConfigController : Controller
{
    private readonly IAssetCategoryConfigService _svc;
    private readonly IDictionaryService _dict;
    private readonly ICurrentUserAccessor _user;

    public AssetCategoryConfigController(IAssetCategoryConfigService svc, IDictionaryService dict, ICurrentUserAccessor user)
    {
        _svc = svc; _dict = dict; _user = user;
    }

    private async Task LoadViewBag()
    {
        var cats = await _dict.ListByTypeAsync(DictTypes.Category);
        ViewBag.Categories = cats;
        ViewBag.LifecycleTypes = LifecycleType.All;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        _user.RequireAdmin();
        var list = await _svc.ListAllAsync();
        await LoadViewBag();
        return View(list);
    }

    [HttpGet("edit/{id:int?}")]
    public async Task<IActionResult> Edit(int? id)
    {
        _user.RequireAdmin();
        await LoadViewBag();
        AssetCategoryConfigSaveRequest model;
        if (id is int did && did > 0)
        {
            var dto = await _svc.GetByIdAsync(did) ?? throw new NotFoundException("配置不存在");
            model = new AssetCategoryConfigSaveRequest
            {
                Id = dto.Id,
                CategoryDictKey = dto.CategoryDictKey,
                CategoryName = dto.CategoryName,
                LifecycleType = dto.LifecycleType,
                HasUsageCount = dto.HasUsageCount,
                HasReplaceCount = dto.HasReplaceCount,
                HasDuration = dto.HasDuration,
                AvailableOperations = string.Join(",", dto.AvailableOperations),
                Remark = dto.Remark,
            };
        }
        else
        {
            model = new AssetCategoryConfigSaveRequest
            {
                LifecycleType = MoldLifeSys.Shared.Constants.LifecycleType.MoldFull,
                HasUsageCount = true,
                HasReplaceCount = false,
                HasDuration = false,
                AvailableOperations = "OnMachine,OffMachine,Repair,ConfirmRepair,ChangeBlade,Scrap",
            };
        }
        return View(model);
    }

    [HttpPost("edit/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AssetCategoryConfigSaveRequest req)
    {
        _user.RequireAdmin();
        await LoadViewBag();
        if (!ModelState.IsValid) return View(req);
        try
        {
            await _svc.SaveAsync(req);
            TempData["Toast"] = "配置已保存";
            return RedirectToAction("Index");
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(req);
        }
    }

    [HttpPost("delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        _user.RequireAdmin();
        try
        {
            await _svc.DeleteAsync(id);
            TempData["Toast"] = "配置已删除";
        }
        catch (AppException ex)
        {
            TempData["Toast"] = "删除失败：" + ex.Message;
        }
        return RedirectToAction("Index");
    }
}
