using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers;

[Authorize]
public class MachineController : Controller
{
    private readonly IMachineService _machine;
    private readonly IExcelExporter _excel;

    public MachineController(IMachineService machine, IExcelExporter excel)
    {
        _machine = machine; _excel = excel;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? machineNo, string? projectCode)
    {
        List<MachineInUseDto> byMachine = new();
        List<MachineInUseDto> byMold = new();
        if (!string.IsNullOrWhiteSpace(machineNo))
            byMachine = await _machine.ListInUseAsync(machineNo.Trim());
        if (!string.IsNullOrWhiteSpace(projectCode))
            byMold = await _machine.FindByMoldAsync(projectCode.Trim());

        ViewBag.MachineNo = machineNo;
        ViewBag.ProjectCode = projectCode;
        ViewBag.ByMachine = byMachine;
        ViewBag.ByMold = byMold;

        // 默认展示全部在位
        if (string.IsNullOrWhiteSpace(machineNo) && string.IsNullOrWhiteSpace(projectCode))
        {
            var all = await _machine.ListInUseAsync(null);
            ViewBag.AllInUse = all;
        }

        return View();
    }

    [HttpGet("machine/export")]
    public async Task<IActionResult> Export(string? machineNo)
    {
        var list = await _machine.ListInUseAsync(string.IsNullOrWhiteSpace(machineNo) ? null : machineNo.Trim());
        var bytes = await _excel.ExportMachineInUseAsync(list);
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"机台在位_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
    }
}
