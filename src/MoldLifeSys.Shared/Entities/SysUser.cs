using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MoldLifeSys.Shared.Entities;

/// <summary>
/// 系统用户表（PC 端台账用户与手机端操作员共用）。
/// 密码：MD5(Salt + Password) 16 进制小写 32 字符，盐随机 16 位。
/// </summary>
[Table("SysUser")]
public class SysUser
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    /// <summary>账号（全局唯一）。</summary>
    [Required]
    [MaxLength(50)]
    public string Account { get; set; } = string.Empty;

    /// <summary>用户名（中文名）。</summary>
    [Required]
    [MaxLength(50)]
    public string UserName { get; set; } = string.Empty;

    /// <summary>密码哈希（MD5 16 进制小写）。</summary>
    [Required]
    [MaxLength(64)]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>盐（随机 16 位 ASCII）。</summary>
    [Required]
    [MaxLength(32)]
    public string PasswordSalt { get; set; } = string.Empty;

    /// <summary>角色（0普通 1管理员 2授权账号）。</summary>
    [Required]
    public int Role { get; set; } = 0;

    [Required]
    public bool IsEnabled { get; set; } = true;

    [MaxLength(200)]
    public string? Remark { get; set; }

    /// <summary>Platform user ID.</summary>
    public long? PlatformUserId { get; set; }

    /// <summary>Platform employee number.</summary>
    [MaxLength(50)]
    public string? EmployeeNo { get; set; }

    /// <summary>DingTalk user ID.</summary>
    [MaxLength(100)]
    public string? DingTalkUserId { get; set; }

    /// <summary>Platform department.</summary>
    [MaxLength(200)]
    public string? Department { get; set; }

    [Required]
    [Column(TypeName = "datetime2(7)")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required]
    [Column(TypeName = "datetime2(7)")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [Column(TypeName = "datetime2(7)")]
    public DateTime? LastLoginAt { get; set; }
}
