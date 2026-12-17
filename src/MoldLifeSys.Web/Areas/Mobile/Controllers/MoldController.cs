using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Shared.StateMachine;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Areas.Mobile.Controllers;

[Area("Mobile")]
[Route("mobile/mold")]
[Authorize]
public class MoldController : Controller
{
    private readonly IMoldService _mold;
    private readonly ICurrentUserAccessor _user;

    public MoldController(IMoldService mold, ICurrentUserAccessor user)
    {
        _mold = mold; _user = user;
    }

    /// <summary>模具详情（钉钉扫码 / 主页扫码入口）。</summary>
    [HttpGet("detail")]
    public async Task<IActionResult> Detail(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            TempData["Toast"] = "工程编号不能为空";
            return RedirectToAction("Index", "Home");
        }

        var dto = await _mold.GetByProjectCodeAsync(code.Trim());
        if (dto is null)
        {
            TempData["Toast"] = $"未找到工程编号 [{code}] 对应的模具";
            return RedirectToAction("Index", "Home");
        }

        // 把当前用户可执行的操作透传到视图
        var ops = StatusFlow.ListOperations(dto.CurrentStatus).ToList();
        dto.AllowedOperations = ops;
        // 是否需要寿命预警
        dto.NeedsWarning = dto.LastUsageCount >= 80; // 与业务规则一致（默认阈值）
        return View(dto);
    }

    // ==================== 下机 ====================
    [HttpGet("{id:int}/off-machine")]
    public async Task<IActionResult> OffMachine(int id)
    {
        var dto = await _mold.GetByIdAsync(id) ?? throw new NotFoundException("模具不存在");
        if (!StatusFlow.CanExecute(dto.CurrentStatus, "OffMachine"))
        {
            TempData["Toast"] = $"当前状态[{MoldStatus.NameOf(dto.CurrentStatus)}]不允许下机操作";
            return RedirectToAction(nameof(Detail), new { code = dto.ProjectCode });
        }
        return View(new OffMachineFormViewModel
        {
            MoldId = dto.Id,
            ProjectCode = dto.ProjectCode,
            MoldName = dto.MoldName,
            CurrentStatusName = dto.CurrentStatusName,
            MachineNo = dto.CurrentMachineNo,
        });
    }

    [HttpPost("{id:int}/off-machine")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OffMachine(int id, OffMachineFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var u = _user.User ?? throw new UnauthorizedException();
            await _mold.OffMachineAsync(id, new OffMachineRequest
            {
                UsageCount = model.UsageCount,
                Reason = model.Reason ?? string.Empty,
                Remark = model.Remark,
                MachineNo = model.MachineNo,
            }, u);
            TempData["Toast"] = "下机成功";
            return RedirectToAction(nameof(Detail), new { code = model.ProjectCode });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    // ==================== 上机 ====================
    [HttpGet("{id:int}/on-machine")]
    public async Task<IActionResult> OnMachine(int id)
    {
        var dto = await _mold.GetByIdAsync(id) ?? throw new NotFoundException("模具不存在");
        if (!StatusFlow.CanExecute(dto.CurrentStatus, "OnMachine"))
        {
            TempData["Toast"] = $"当前状态[{MoldStatus.NameOf(dto.CurrentStatus)}]不允许上机操作";
            return RedirectToAction(nameof(Detail), new { code = dto.ProjectCode });
        }
        return View(new OnMachineFormViewModel
        {
            MoldId = dto.Id,
            ProjectCode = dto.ProjectCode,
            MoldName = dto.MoldName,
            CurrentStatusName = dto.CurrentStatusName,
            TotalUsageCount = dto.TotalUsageCount,
            NeedsWarning = dto.LastUsageCount >= 80,
            LastUsageCount = dto.LastUsageCount,
        });
    }

    [HttpPost("{id:int}/on-machine")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OnMachine(int id, OnMachineFormViewModel model)
    {
        var u = _user.User ?? throw new UnauthorizedException();
        try
        {
            await _mold.OnMachineAsync(id, new OnMachineRequest
            {
                MachineNo = model.MachineNo ?? string.Empty,
                WarningConfirmed = model.WarningConfirmed,
                Remark = model.Remark,
            }, u);
            TempData["Toast"] = "上机成功";
            return RedirectToAction(nameof(Detail), new { code = model.ProjectCode });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            // 二次确认场景：需要提示预警（前端展示确认勾选）
            if (ex.Code == 1001) model.NeedsWarning = true;
            return View(model);
        }
    }

    // ==================== 返厂/维修 ====================
    [HttpGet("{id:int}/repair")]
    public async Task<IActionResult> Repair(int id)
    {
        var dto = await _mold.GetByIdAsync(id) ?? throw new NotFoundException("模具不存在");
        if (!StatusFlow.CanExecute(dto.CurrentStatus, "Repair"))
        {
            TempData["Toast"] = $"当前状态[{MoldStatus.NameOf(dto.CurrentStatus)}]不允许维修操作";
            return RedirectToAction(nameof(Detail), new { code = dto.ProjectCode });
        }
        return View(new RepairFormViewModel
        {
            MoldId = dto.Id,
            ProjectCode = dto.ProjectCode,
            MoldName = dto.MoldName,
            CurrentStatusName = dto.CurrentStatusName,
        });
    }

    [HttpPost("{id:int}/repair")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Repair(int id, RepairFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.OptionKey))
            ModelState.AddModelError(nameof(model.OptionKey), "请选择维修选项");
        if (!ModelState.IsValid) return View(model);

        try
        {
            var u = _user.User ?? throw new UnauthorizedException();
            await _mold.RepairAsync(id, new RepairRequest
            {
                OptionKey = model.OptionKey!,
                Remark = model.Remark,
            }, u);
            TempData["Toast"] = "维修/出库登记成功";
            return RedirectToAction(nameof(Detail), new { code = model.ProjectCode });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    // ==================== 维修结果确认/出库 ====================
    [HttpGet("{id:int}/confirm-repair")]
    public async Task<IActionResult> ConfirmRepair(int id)
    {
        var dto = await _mold.GetByIdAsync(id) ?? throw new NotFoundException("模具不存在");
        if (!StatusFlow.CanExecute(dto.CurrentStatus, "ConfirmRepair"))
        {
            TempData["Toast"] = $"当前状态[{MoldStatus.NameOf(dto.CurrentStatus)}]不允许确认/出库操作";
            return RedirectToAction(nameof(Detail), new { code = dto.ProjectCode });
        }
        var isStock = dto.CurrentStatus == MoldStatus.InStock;
        return View(new ConfirmRepairFormViewModel
        {
            MoldId = dto.Id,
            ProjectCode = dto.ProjectCode,
            MoldName = dto.MoldName,
            CurrentStatusName = dto.CurrentStatusName,
            IsStockState = isStock,
            ToolIntact = isStock,
            MoldShapeGood = isStock,
        });
    }

    [HttpPost("{id:int}/confirm-repair")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmRepair(int id, ConfirmRepairFormViewModel model)
    {
        // 维修类状态强制要求勾选两个复选框
        if (!model.IsStockState)
        {
            if (!model.ToolIntact) ModelState.AddModelError(nameof(model.ToolIntact), "必须确认刀具完好");
            if (!model.MoldShapeGood) ModelState.AddModelError(nameof(model.MoldShapeGood), "必须确认模组外型良好");
        }
        if (!ModelState.IsValid) return View(model);
        try
        {
            var u = _user.User ?? throw new UnauthorizedException();
            await _mold.ConfirmRepairAsync(id, new ConfirmRepairRequest
            {
                ToolIntact = model.ToolIntact,
                MoldShapeGood = model.MoldShapeGood,
                Remark = model.Remark,
            }, u);
            TempData["Toast"] = "已确认/出库，状态变更为「预备上机」";
            return RedirectToAction(nameof(Detail), new { code = model.ProjectCode });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    // ==================== 换刀 ====================
    [HttpGet("{id:int}/change-blade")]
    public async Task<IActionResult> ChangeBlade(int id)
    {
        var dto = await _mold.GetByIdAsync(id) ?? throw new NotFoundException("模具不存在");
        if (!StatusFlow.CanExecute(dto.CurrentStatus, "ChangeBlade"))
        {
            TempData["Toast"] = $"当前状态[{MoldStatus.NameOf(dto.CurrentStatus)}]不允许换刀操作";
            return RedirectToAction(nameof(Detail), new { code = dto.ProjectCode });
        }
        return View(new AdminPasswordFormViewModel
        {
            MoldId = dto.Id,
            ProjectCode = dto.ProjectCode,
            MoldName = dto.MoldName,
            CurrentStatusName = dto.CurrentStatusName,
            Action = "ChangeBlade",
        });
    }

    [HttpPost("{id:int}/change-blade")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeBlade(int id, AdminPasswordFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var u = _user.User ?? throw new UnauthorizedException();
            await _mold.ChangeBladeAsync(id, new AdminPasswordRequest
            {
                Password = model.Password ?? string.Empty,
                Remark = model.Remark,
            }, u);
            TempData["Toast"] = "换刀成功，总使用次数已重置";
            return RedirectToAction(nameof(Detail), new { code = model.ProjectCode });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    // ==================== 报废 ====================
    [HttpGet("{id:int}/scrap")]
    public async Task<IActionResult> Scrap(int id)
    {
        var dto = await _mold.GetByIdAsync(id) ?? throw new NotFoundException("模具不存在");
        if (!StatusFlow.CanExecute(dto.CurrentStatus, "Scrap"))
        {
            TempData["Toast"] = $"当前状态[{MoldStatus.NameOf(dto.CurrentStatus)}]不允许报废操作";
            return RedirectToAction(nameof(Detail), new { code = dto.ProjectCode });
        }
        return View(new AdminPasswordFormViewModel
        {
            MoldId = dto.Id,
            ProjectCode = dto.ProjectCode,
            MoldName = dto.MoldName,
            CurrentStatusName = dto.CurrentStatusName,
            Action = "Scrap",
        });
    }

    [HttpPost("{id:int}/scrap")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Scrap(int id, AdminPasswordFormViewModel model)
    {
        if (!model.ConfirmScrap)
            ModelState.AddModelError(nameof(model.ConfirmScrap), "请勾选报废确认");
        if (!ModelState.IsValid) return View(model);
        try
        {
            var u = _user.User ?? throw new UnauthorizedException();
            await _mold.ScrapAsync(id, new AdminPasswordRequest
            {
                Password = model.Password ?? string.Empty,
                Remark = model.Remark,
            }, u);
            TempData["Toast"] = "已报废登记";
            return RedirectToAction(nameof(Detail), new { code = model.ProjectCode });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    // ==================== 易损件更换 ====================
    [HttpGet("{id:int}/replace")]
    public async Task<IActionResult> Replace(int id)
    {
        var dto = await _mold.GetByIdAsync(id) ?? throw new NotFoundException("资产不存在");
        if (dto.CurrentStatus != MoldStatus.InUse)
        {
            TempData["Toast"] = $"当前状态[{dto.CurrentStatusName}]不允许更换，请先安装/上机";
            return RedirectToAction(nameof(Detail), new { code = dto.ProjectCode });
        }
        if (!dto.HasReplaceCount)
        {
            TempData["Toast"] = "该资产分类不支持更换操作";
            return RedirectToAction(nameof(Detail), new { code = dto.ProjectCode });
        }
        return View(new ReplaceFormViewModel
        {
            MoldId = dto.Id,
            ProjectCode = dto.ProjectCode,
            MoldName = dto.MoldName,
            CurrentStatusName = dto.CurrentStatusName,
            TotalReplaceCount = dto.TotalReplaceCount,
            UsageDurationDays = dto.UsageDurationDays,
            InstalledAt = dto.InstalledAt,
            LastReplaceAt = dto.LastReplaceAt,
        });
    }

    [HttpPost("{id:int}/replace")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Replace(int id, ReplaceFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var u = _user.User ?? throw new UnauthorizedException();
            await _mold.ReplaceAsync(id, new ReplaceRequest
            {
                Remark = model.Remark,
                ReplaceCount = model.ReplaceCount <= 0 ? 1 : model.ReplaceCount,
            }, u);
            TempData["Toast"] = "更换登记成功";
            return RedirectToAction(nameof(Detail), new { code = model.ProjectCode });
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }
}

// ============ 视图模型 ============
public class OffMachineFormViewModel
{
    public int MoldId { get; set; }
    public string ProjectCode { get; set; } = string.Empty;
    public string MoldName { get; set; } = string.Empty;
    public string CurrentStatusName { get; set; } = string.Empty;
    public string? MachineNo { get; set; }
    [System.ComponentModel.DataAnnotations.Range(0, 100)]
    public int UsageCount { get; set; }
    [System.ComponentModel.DataAnnotations.Required]
    public string? Reason { get; set; }
    public string? Remark { get; set; }
}

public class OnMachineFormViewModel
{
    public int MoldId { get; set; }
    public string ProjectCode { get; set; } = string.Empty;
    public string MoldName { get; set; } = string.Empty;
    public string CurrentStatusName { get; set; } = string.Empty;
    public int TotalUsageCount { get; set; }
    public int LastUsageCount { get; set; }
    public bool NeedsWarning { get; set; }
    [System.ComponentModel.DataAnnotations.Required]
    public string? MachineNo { get; set; }
    public bool WarningConfirmed { get; set; }
    public string? Remark { get; set; }
}

public class RepairFormViewModel
{
    public int MoldId { get; set; }
    public string ProjectCode { get; set; } = string.Empty;
    public string MoldName { get; set; } = string.Empty;
    public string CurrentStatusName { get; set; } = string.Empty;
    public string? OptionKey { get; set; }
    public string? Remark { get; set; }
}

public class ConfirmRepairFormViewModel
{
    public int MoldId { get; set; }
    public string ProjectCode { get; set; } = string.Empty;
    public string MoldName { get; set; } = string.Empty;
    public string CurrentStatusName { get; set; } = string.Empty;
    public bool IsStockState { get; set; }
    public bool ToolIntact { get; set; }
    public bool MoldShapeGood { get; set; }
    public string? Remark { get; set; }
}

public class AdminPasswordFormViewModel
{
    public int MoldId { get; set; }
    public string ProjectCode { get; set; } = string.Empty;
    public string MoldName { get; set; } = string.Empty;
    public string CurrentStatusName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty; // ChangeBlade / Scrap
    [System.ComponentModel.DataAnnotations.Required]
    public string? Password { get; set; }
    public bool ConfirmScrap { get; set; }
    public string? Remark { get; set; }
}

public class ReplaceFormViewModel
{
    public int MoldId { get; set; }
    public string ProjectCode { get; set; } = string.Empty;
    public string MoldName { get; set; } = string.Empty;
    public string CurrentStatusName { get; set; } = string.Empty;
    public int TotalReplaceCount { get; set; }
    public int? UsageDurationDays { get; set; }
    public DateTime? InstalledAt { get; set; }
    public DateTime? LastReplaceAt { get; set; }
    public int ReplaceCount { get; set; } = 1;
    public string? Remark { get; set; }
}
