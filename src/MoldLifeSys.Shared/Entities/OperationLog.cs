using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MoldLifeSys.Shared.Entities;

/// <summary>
/// 操作日志表（模具状态流转与基础数据修改）。
/// </summary>
[Table("OperationLog")]
public class OperationLog
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    public int? MoldId { get; set; }

    /// <summary>冗余工程编号（无 Mold 也能查询）。</summary>
    [MaxLength(50)]
    public string? ProjectCode { get; set; }

    /// <summary>操作类型（参考 OperationType 常量）。</summary>
    [Required]
    [MaxLength(50)]
    public string OperationType { get; set; } = string.Empty;

    public int? StatusFrom { get; set; }

    public int? StatusTo { get; set; }

    /// <summary>本次使用次数（万次，仅下机时填写）。</summary>
    public int? UsageCount { get; set; }

    /// <summary>本次更换次数增量（易损件更换时填写，通常为 1）。</summary>
    public int? ReplaceCount { get; set; }

    /// <summary>使用时长（天，易损件更换时填写，距上次安装/更换的天数）。</summary>
    public int? UsageDurationDays { get; set; }

    [MaxLength(50)]
    public string? MachineNo { get; set; }

    public int? OperatorId { get; set; }

    [MaxLength(50)]
    public string? OperatorAccount { get; set; }

    [MaxLength(50)]
    public string? OperatorName { get; set; }

    [MaxLength(50)]
    public string? IPAddress { get; set; }

    [MaxLength(500)]
    public string? Remark { get; set; }

    [Required]
    [Column(TypeName = "datetime2(7)")]
    public DateTime OperatedAt { get; set; } = DateTime.UtcNow;
}
