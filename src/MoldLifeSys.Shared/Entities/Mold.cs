using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MoldLifeSys.Shared.Constants;

namespace MoldLifeSys.Shared.Entities;

/// <summary>
/// 模具主表。
/// 单位：万次（TotalUsageCount / LastUsageCount）。
/// </summary>
[Table("Mold")]
public class Mold
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    /// <summary>工程编号（唯一码，全局唯一主键）。</summary>
    [Required]
    [MaxLength(50)]
    public string ProjectCode { get; set; } = string.Empty;

    /// <summary>模具名称。</summary>
    [Required]
    [MaxLength(100)]
    public string MoldName { get; set; } = string.Empty;

    /// <summary>出厂日期。</summary>
    [Required]
    [Column(TypeName = "date")]
    public DateTime FactoryDate { get; set; }

    /// <summary>制造公司字典 Id（Dictionary.Manufacturer）。</summary>
    public int? ManufacturerId { get; set; }

    /// <summary>正负极字典 Id（Dictionary.Polarity）。</summary>
    public int? PolarityId { get; set; }

    /// <summary>模具分类字典 Id（Dictionary.Category）。</summary>
    public int? CategoryId { get; set; }

    /// <summary>当前状态（参考 MoldStatus 常量）。</summary>
    [Required]
    public int CurrentStatus { get; set; } = MoldStatus.InStock;

    /// <summary>总使用次数（万次）。仅换刀重置为 0。</summary>
    [Required]
    public int TotalUsageCount { get; set; } = 0;

    /// <summary>前次使用次数（万次）。维修出库/预备上机时重置为 0。</summary>
    [Required]
    public int LastUsageCount { get; set; } = 0;

    /// <summary>当前机台号（无上机时为 null）。</summary>
    [MaxLength(50)]
    public string? CurrentMachineNo { get; set; }

    /// <summary>累计上机次数。</summary>
    [Required]
    public int TotalOnMachineCount { get; set; } = 0;

    /// <summary>累计下机次数。</summary>
    [Required]
    public int TotalOffMachineCount { get; set; } = 0;

    /// <summary>累计返修次数（寄发供应商 + 自主维修）。</summary>
    [Required]
    public int TotalRepairCount { get; set; } = 0;

    /// <summary>累计更换次数（易损件专用，模具/切刀为 0）。</summary>
    [Required]
    public int TotalReplaceCount { get; set; } = 0;

    /// <summary>上次更换时间（易损件专用，用于计算使用时长）。</summary>
    [Column(TypeName = "datetime2(7)")]
    public DateTime? LastReplaceAt { get; set; }

    /// <summary>当前安装时间（易损件专用，用于计算本次使用时长）。</summary>
    [Column(TypeName = "datetime2(7)")]
    public DateTime? InstalledAt { get; set; }

    [MaxLength(500)]
    public string? Remark { get; set; }

    /// <summary>软删除。</summary>
    [Required]
    public bool IsDeleted { get; set; } = false;

    [Required]
    [Column(TypeName = "datetime2(7)")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required]
    [Column(TypeName = "datetime2(7)")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // ============== 导航属性 ==============
    [ForeignKey(nameof(ManufacturerId))]
    public Dictionary? Manufacturer { get; set; }

    [ForeignKey(nameof(PolarityId))]
    public Dictionary? Polarity { get; set; }

    [ForeignKey(nameof(CategoryId))]
    public Dictionary? Category { get; set; }
}
