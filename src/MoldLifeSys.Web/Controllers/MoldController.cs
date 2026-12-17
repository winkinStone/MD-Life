using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers;

[Authorize]
public class MoldController : Controller
{
    private readonly IMoldService _mold;
    private readonly IDictionaryService _dict;
    private readonly IExcelExporter _excel;

    public MoldController(IMoldService mold, IDictionaryService dict, IExcelExporter excel)
    {
        _mold = mold; _dict = dict; _excel = excel;
    }

    // 综合查询
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] MoldQueryRequest req, int pageIndex = 1, int pageSize = 20)
    {
        if (req == null) req = new MoldQueryRequest();
        req.PageIndex = pageIndex <= 0 ? 1 : pageIndex;
        req.PageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 200);

        var p = await _mold.QueryAsync(req);
        ViewBag.Query = req;
        ViewBag.Manufacturers = await _dict.ListByTypeAsync(DictTypes.Manufacturer);
        ViewBag.Polarities = await _dict.ListByTypeAsync(DictTypes.Polarity);
        ViewBag.Categories = await _dict.ListByTypeAsync(DictTypes.Category);
        ViewBag.StatusList = MoldStatus.All;
        return View(p);
    }

    [HttpGet("mold/export")]
    public async Task<IActionResult> Export([FromQuery] MoldQueryRequest req)
    {
        if (req == null) req = new MoldQueryRequest();
        req.PageIndex = 1;
        req.PageSize = 50000;
        var p = await _mold.QueryAsync(req);
        var bytes = await _excel.ExportMoldsAsync(p.Items);
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"模具列表_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
    }

    // 模具详情（弹窗式展示）
    [HttpGet("detail/{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var dto = await _mold.GetByIdAsync(id);
        if (dto is null) return NotFound();
        return View(dto);
    }
}
