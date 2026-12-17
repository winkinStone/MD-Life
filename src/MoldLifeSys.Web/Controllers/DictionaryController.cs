using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers;

[Authorize]
[Route("[controller]")]
public class DictionaryController : Controller
{
    private readonly IDictionaryService _dict;
    private readonly ICurrentUserAccessor _user;

    public DictionaryController(IDictionaryService dict, ICurrentUserAccessor user)
    {
        _dict = dict; _user = user;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? type)
    {
        _user.RequireAdmin();
        var all = await _dict.ListAllGroupedAsync();
        ViewBag.Types = DictTypes.All;
        ViewBag.SelectedType = type;
        ViewBag.Grouped = all;
        ViewBag.TypeLabels = DictTypes.Labels;
        return View();
    }

    [HttpGet("edit/{id:int?}")]
    public async Task<IActionResult> Edit(int? id, string? type)
    {
        _user.RequireAdmin();
        DictionarySaveRequest model;
        if (id is int did && did > 0)
        {
            var dto = await _dict.GetByIdAsync(did) ?? throw new NotFoundException("字典项不存在");
            model = new DictionarySaveRequest
            {
                Id = dto.Id, DictType = dto.DictType, DictKey = dto.DictKey,
                DictValue = dto.DictValue, SortOrder = dto.SortOrder,
                IsEnabled = dto.IsEnabled, Remark = dto.Remark,
            };
        }
        else
        {
            model = new DictionarySaveRequest
            {
                DictType = type ?? DictTypes.Manufacturer, IsEnabled = true,
            };
        }
        ViewBag.Types = DictTypes.All;
        ViewBag.TypeLabels = DictTypes.Labels;
        return View(model);
    }

    [HttpPost("edit/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(DictionarySaveRequest req)
    {
        _user.RequireAdmin();
        ViewBag.Types = DictTypes.All;
        ViewBag.TypeLabels = DictTypes.Labels;
        if (!ModelState.IsValid) return View(req);
        try
        {
            await _dict.SaveAsync(req);
            TempData["Toast"] = "字典项已保存";
            return RedirectToAction("Index", new { type = req.DictType });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(req);
        }
    }

    [HttpPost("delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? type)
    {
        _user.RequireAdmin();
        try
        {
            await _dict.DeleteAsync(id);
            TempData["Toast"] = "字典项已删除";
        }
        catch (AppException ex)
        {
            TempData["Toast"] = "删除失败：" + ex.Message;
        }
        return RedirectToAction("Index", new { type });
    }
}
