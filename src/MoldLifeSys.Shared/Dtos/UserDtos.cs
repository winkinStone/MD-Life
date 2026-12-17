using System.ComponentModel.DataAnnotations;
using MoldLifeSys.Shared.Entities;

namespace MoldLifeSys.Shared.Dtos;

/// <summary>登录请求。</summary>
public class LoginRequest
{
    [Required, MaxLength(50)]
    public string Account { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    /// <summary>登录验证码（PC 端可选）。</summary>
    public string? Captcha { get; set; }

    /// <summary>登录验证码缓存键（PC 端可选）。</summary>
    public string? CaptchaKey { get; set; }
}

/// <summary>登录成功响应。</summary>
public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserInfoDto User { get; set; } = new();
}

/// <summary>用户信息（Token Payload 与会话信息）。</summary>
public class UserInfoDto
{
    public int Id { get; set; }
    public string Account { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public int Role { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public bool IsAdmin => Role == 1 || Role == 2;
}

/// <summary>用户管理 DTO（新增/编辑）。</summary>
public class UserSaveRequest
{
    public int? Id { get; set; }

    [Required, MaxLength(50)]
    public string Account { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string UserName { get; set; } = string.Empty;

    /// <summary>新增时必填，编辑时为空表示不改密码。</summary>
    public string? Password { get; set; }

    [Required]
    public int Role { get; set; } = 0;

    public bool IsEnabled { get; set; } = true;

    [MaxLength(200)]
    public string? Remark { get; set; }
}

/// <summary>用户列表项。</summary>
public class UserListItemDto
{
    public int Id { get; set; }
    public string Account { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public int Role { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    /// <summary>是否来自外部平台同步（PlatformUserId 有值即视为平台用户）。</summary>
    public bool IsPlatformUser { get; set; }
}

/// <summary>重置密码请求。</summary>
public class ResetPasswordRequest
{
    public int UserId { get; set; }

    [Required]
    public string NewPassword { get; set; } = string.Empty;
}

/// <summary>修改自己的密码。</summary>
public class ChangePasswordRequest
{
    [Required]
    public string OldPassword { get; set; } = string.Empty;

    [Required]
    public string NewPassword { get; set; } = string.Empty;
}
