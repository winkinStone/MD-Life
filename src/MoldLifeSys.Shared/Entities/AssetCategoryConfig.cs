using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MoldLifeSys.Shared.Entities;

/// <summary>
/// 资产分类生命周期配置表。
/// 为每个资产分类（模具/切刀/胶圈/吸嘴等）配置其生命周期行为：
/// 是否有使用次数、是否有更换次数、是否有使用时长、可用操作列表等。
/// 后台可维护，便于将来扩展更多设备零部件或零散物品的台账管控。
/// </summary>
[Table("AssetCategoryConfig")]
public class AssetCategoryConfig
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    /// <summary>对应 Dictionary.Category 的 DictKey。</summary>
    [Required]
    [MaxLength(100)]
    public string CategoryDictKey { get; set; } = string.Empty;

    /// <summary>冗余显示名，便于后台维护。</summary>
    [MaxLength(200)]
    public string? CategoryName { get; set; }

    /// <summary>生命周期类型（参考 LifecycleType 常量）。</summary>
    [Required]
    [MaxLength(50)]
    public string LifecycleType { get; set; } = string.Empty;

    /// <summary>是否有使用次数（万次）概念。</summary>
    [Required]
    public bool HasUsageCount { get; set; } = false;

    /// <summary>是否有更换次数概念（易损件）。</summary>
    [Required]
    public bool HasReplaceCount { get; set; } = false;

    /// <summary>是否有使用时长（天）概念（易损件）。</summary>
    [Required]
    public bool HasDuration { get; set; } = false;

    /// <summary>可用操作列表，逗号分隔（如 OnMachine,OffMachine,Replace,Scrap）。</summary>
    [MaxLength(500)]
    public string? AvailableOperations { get; set; }

    public int SortOrder { get; set; } = 0;

    [MaxLength(200)]
    public string? Remark { get; set; }

    [Required]
    [Column(TypeName = "datetime2(7)")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required]
    [Column(TypeName = "datetime2(7)")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>获取可用操作列表（解析逗号分隔字符串）。</summary>
    [NotMapped]
    public List<string> OperationList =>
        string.IsNullOrWhiteSpace(AvailableOperations)
            ? new List<string>()
            : AvailableOperations.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
}
