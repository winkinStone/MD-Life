using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers;

[Authorize]
[Route("[controller]")]
public class UserController : Controller
{
    private readonly IUserService _userSvc;
    private readonly ICurrentUserAccessor _user;
    private readonly IExcelExporter _excel;

    public UserController(IUserService userSvc, ICurrentUserAccessor user, IExcelExporter excel)
    {
        _userSvc = userSvc; _user = user; _excel = excel;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? keyword, int? role,
        bool? isEnabled, int pageIndex = 1, int pageSize = 20)
    {
        _user.RequireAdmin();
        var p = await _userSvc.ListAsync(keyword, role, isEnabled, pageIndex, pageSize);
        ViewBag.Keyword = keyword;
        ViewBag.Role = role;
        ViewBag.IsEnabled = isEnabled;
        ViewBag.Roles = UserRole.All;
        return View(p);
    }

    [HttpGet("edit/{id:int?}")]
    public async Task<IActionResult> Edit(int? id)
    {
        _user.RequireAdmin();
        UserSaveRequest model;
        if (id is int uid && uid > 0)
        {
            var dto = await _userSvc.GetByIdAsync(uid) ?? throw new NotFoundException("用户不存在");
            if (dto.IsPlatformUser)
            {
                TempData["Toast"] = "平台同步的用户信息请在外部平台修改，本系统不提供编辑";
                return RedirectToAction(nameof(Index));
            }
            model = new UserSaveRequest
            {
                Id = dto.Id, Account = dto.Account, UserName = dto.UserName,
                Role = dto.Role, IsEnabled = dto.IsEnabled, Remark = dto.Remark,
            };
        }
        else
        {
            model = new UserSaveRequest { IsEnabled = true };
        }
        ViewBag.Roles = UserRole.All;
        return View(model);
    }

    [HttpPost("edit/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserSaveRequest req)
    {
        _user.RequireAdmin();
        ViewBag.Roles = UserRole.All;
        if (!ModelState.IsValid) return View(req);
        try
        {
            // 服务端二次校验：新用户必须有密码
            if ((!req.Id.HasValue || req.Id == 0) && string.IsNullOrWhiteSpace(req.Password))
            {
                ModelState.AddModelError(nameof(req.Password), "新增用户必须填写密码");
                return View(req);
            }
            await _userSvc.SaveAsync(req);
            TempData["Toast"] = "用户保存成功";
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
            await _userSvc.DeleteAsync(id);
            TempData["Toast"] = "用户已删除";
        }
        catch (AppException ex)
        {
            TempData["Toast"] = "删除失败：" + ex.Message;
        }
        return RedirectToAction("Index");
    }

    [HttpGet("reset-password/{id:int}")]
    public async Task<IActionResult> ResetPassword(int id)
    {
        _user.RequireAdmin();
        var dto = await _userSvc.GetByIdAsync(id) ?? throw new NotFoundException("用户不存在");
        if (dto.IsPlatformUser)
        {
            TempData["Toast"] = "平台同步的用户密码请在外部平台修改";
            return RedirectToAction(nameof(Index));
        }
        return View(new ResetPasswordViewModel { UserId = id, Account = dto.Account, UserName = dto.UserName });
    }

    [HttpPost("reset-password/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        _user.RequireAdmin();
        if (!ModelState.IsValid) return View(model);
        try
        {
            await _userSvc.ResetPasswordAsync(model.UserId, model.NewPassword ?? string.Empty);
            TempData["Toast"] = "密码已重置";
            return RedirectToAction("Index");
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export(string? keyword, int? role, bool? isEnabled)
    {
        _user.RequireAdmin();
        var p = await _userSvc.ListAsync(keyword, role, isEnabled, 1, 50000);
        var bytes = await _excel.ExportUsersAsync(p.Items);
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"用户列表_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
    }
}

public class ResetPasswordViewModel
{
    public int UserId { get; set; }
    public string Account { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string? NewPassword { get; set; }
    public string? ConfirmPassword { get; set; }
}
