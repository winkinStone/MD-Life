using System.ComponentModel.DataAnnotations;
using MoldLifeSys.Shared.Constants;

namespace MoldLifeSys.Shared.Dtos;

// ====================================================================
// 模具基础信息相关 DTO
// ====================================================================

/// <summary>建档/修改请求。</summary>
public class MoldSaveRequest
{
    [Required, MaxLength(50)]
    public string ProjectCode { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string MoldName { get; set; } = string.Empty;

    [Required]
    public DateTime FactoryDate { get; set; }

    public int? ManufacturerId { get; set; }
    public int? PolarityId { get; set; }
    public int? CategoryId { get; set; }
    [MaxLength(500)]
    public string? Remark { get; set; }
}

/// <summary>模具详情展示（含字典展示文本）。</summary>
public class MoldDetailDto
{
    public int Id { get; set; }
    public string ProjectCode { get; set; } = string.Empty;
    public string MoldName { get; set; } = string.Empty;
    public DateTime FactoryDate { get; set; }
    public int? ManufacturerId { get; set; }
    public string? ManufacturerName { get; set; }
    public int? PolarityId { get; set; }
    public string? PolarityName { get; set; }
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public int CurrentStatus { get; set; }
    public string CurrentStatusName { get; set; } = string.Empty;
    public int TotalUsageCount { get; set; }
    public int LastUsageCount { get; set; }
    public string? CurrentMachineNo { get; set; }
    public int TotalOnMachineCount { get; set; }
    public int TotalOffMachineCount { get; set; }
    public int TotalRepairCount { get; set; }

    /// <summary>累计更换次数（易损件专用）。</summary>
    public int TotalReplaceCount { get; set; }

    /// <summary>上次更换时间（易损件专用）。</summary>
    public DateTime? LastReplaceAt { get; set; }

    /// <summary>当前安装时间（易损件专用）。</summary>
    public DateTime? InstalledAt { get; set; }

    /// <summary>本次已使用天数（易损件专用，自动计算 = 今天 - InstalledAt）。</summary>
    public int? UsageDurationDays { get; set; }

    // ========== 生命周期配置（由资产分类决定）==========
    /// <summary>生命周期类型（MoldFull / ConsumableSimple / Custom）。</summary>
    public string LifecycleType { get; set; } = Constants.LifecycleType.MoldFull;

    /// <summary>是否有使用次数概念。</summary>
    public bool HasUsageCount { get; set; } = true;

    /// <summary>是否有更换次数概念。</summary>
    public bool HasReplaceCount { get; set; } = false;

    /// <summary>是否有使用时长概念。</summary>
    public bool HasDuration { get; set; } = false;

    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>当前状态可执行的操作列表（供前端展示按钮）。</summary>
    public List<string> AllowedOperations { get; set; } = new();

    /// <summary>是否需要寿命预警（前次使用次数 ≥ 阈值）。</summary>
    public bool NeedsWarning { get; set; }

    /// <summary>二维码内容（URL）。</summary>
    public string? QrCodeUrl { get; set; }
}

/// <summary>综合查询请求。</summary>
public class MoldQueryRequest
{
    public string? ProjectCode { get; set; }
    public string? MoldName { get; set; }
    public int? ManufacturerId { get; set; }
    public int? PolarityId { get; set; }
    public int? CategoryId { get; set; }
    public int? CurrentStatus { get; set; }
    public DateTime? FactoryDateFrom { get; set; }
    public DateTime? FactoryDateTo { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

// ====================================================================
// 状态流转操作请求
// ====================================================================

/// <summary>下机请求。</summary>
public class OffMachineRequest
{
    [Required, Range(0, 100)]
    public int UsageCount { get; set; }

    [Required]
    public string Reason { get; set; } = string.Empty;

    /// <summary>下机原因字典 Key（OffReason），可选，便于统计。</summary>
    public string? ReasonKey { get; set; }

    /// <summary>当前机台号（冗余记录，便于核对）。</summary>
    public string? MachineNo { get; set; }

    [MaxLength(500)]
    public string? Remark { get; set; }
}

/// <summary>上机请求。</summary>
public class OnMachineRequest
{
    [Required, MaxLength(50)]
    public string MachineNo { get; set; } = string.Empty;

    /// <summary>用户在前次使用次数预警时是否二次确认（前端传 true 才放行）。</summary>
    public bool WarningConfirmed { get; set; }

    [MaxLength(500)]
    public string? Remark { get; set; }
}

/// <summary>返厂/维修请求。</summary>
public class RepairRequest
{
    /// <summary>Supplier / Self / Store。</summary>
    [Required]
    public string OptionKey { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Remark { get; set; }
}

/// <summary>维修结果确认/出库请求。</summary>
public class ConfirmRepairRequest
{
    /// <summary>刀具完好（必填 true）。</summary>
    [Required]
    public bool ToolIntact { get; set; }

    /// <summary>模组外型良好（必填 true）。</summary>
    [Required]
    public bool MoldShapeGood { get; set; }

    [MaxLength(500)]
    public string? Remark { get; set; }
}

/// <summary>高危操作密码校验请求（换刀/报废）。</summary>
public class AdminPasswordRequest
{
    [Required]
    public string Password { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Remark { get; set; }
}

/// <summary>易损件更换请求。</summary>
public class ReplaceRequest
{
    /// <summary>更换原因/备注。</summary>
    [MaxLength(500)]
    public string? Remark { get; set; }

    /// <summary>更换次数增量，默认 1。</summary>
    [Range(1, int.MaxValue)]
    public int ReplaceCount { get; set; } = 1;
}
