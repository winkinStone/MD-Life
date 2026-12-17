using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MoldLifeSys.Shared.Entities;

/// <summary>
/// 字典表（通用），覆盖：Manufacturer/Polarity/Category/MachineNo/OffReason/RepairNote。
/// </summary>
[Table("Dictionary")]
public class Dictionary
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    /// <summary>字典分类（参考 DictTypes 常量）。</summary>
    [Required]
    [MaxLength(50)]
    public string DictType { get; set; } = string.Empty;

    /// <summary>字典键。</summary>
    [Required]
    [MaxLength(100)]
    public string DictKey { get; set; } = string.Empty;

    /// <summary>字典值（用于展示）。</summary>
    [Required]
    [MaxLength(200)]
    public string DictValue { get; set; } = string.Empty;

    [Required]
    public int SortOrder { get; set; } = 0;

    [Required]
    public bool IsEnabled { get; set; } = true;

    [MaxLength(200)]
    public string? Remark { get; set; }

    [Required]
    [Column(TypeName = "datetime2(7)")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
