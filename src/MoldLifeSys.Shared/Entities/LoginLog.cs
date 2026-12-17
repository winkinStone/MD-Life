using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MoldLifeSys.Shared.Entities;

/// <summary>
/// 登录与审计日志（PC 端登录、查询、修改操作）。
/// </summary>
[Table("LoginLog")]
public class LoginLog
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Account { get; set; } = string.Empty;

    /// <summary>Login/Logout/Query/Update。</summary>
    [Required]
    [MaxLength(20)]
    public string LoginType { get; set; } = string.Empty;

    [Required]
    public bool IsSuccess { get; set; }

    [MaxLength(50)]
    public string? IPAddress { get; set; }

    [MaxLength(500)]
    public string? Remark { get; set; }

    [Required]
    [Column(TypeName = "datetime2(7)")]
    public DateTime OperatedAt { get; set; } = DateTime.UtcNow;
}
