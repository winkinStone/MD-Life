using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MoldLifeSys.Shared.Entities;

/// <summary>
/// 系统配置表（运行时可修改，覆盖 BusinessRules 默认值）。
/// </summary>
[Table("SystemConfig")]
public class SystemConfig
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string ConfigKey { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? ConfigValue { get; set; }

    [MaxLength(200)]
    public string? Remark { get; set; }

    [Required]
    [Column(TypeName = "datetime2(7)")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
