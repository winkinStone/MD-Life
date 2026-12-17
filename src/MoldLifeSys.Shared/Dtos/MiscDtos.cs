using System.ComponentModel.DataAnnotations;
using MoldLifeSys.Shared.Entities;

namespace MoldLifeSys.Shared.Dtos;

/// <summary>字典项 DTO。</summary>
public class DictionaryDto
{
    public int Id { get; set; }
    public string DictType { get; set; } = string.Empty;
    public string DictKey { get; set; } = string.Empty;
    public string DictValue { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsEnabled { get; set; }
    public string? Remark { get; set; }
}

/// <summary>字典保存请求。</summary>
public class DictionarySaveRequest
{
    public int? Id { get; set; }

    [Required, MaxLength(50)]
    public string DictType { get; set; } = string.Empty;

    /// <summary>
    /// 字典 Key：仅 MachineNo 类型必填（机台号本身），其他类型留空时由 Service 自动用 DictValue 填充。
    /// 用 string? 标记以避免 Nullable 启用下的隐式 [Required]，是否必填由 Service 按类型判定。
    /// </summary>
    [MaxLength(100)]
    public string? DictKey { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string DictValue { get; set; } = string.Empty;

    public int SortOrder { get; set; } = 0;
    public bool IsEnabled { get; set; } = true;

    [MaxLength(200)]
    public string? Remark { get; set; }
}

/// <summary>履历查询请求。</summary>
public class OperationLogQueryRequest
{
    public string? ProjectCode { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public string? OperationType { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

/// <summary>履历列表项。</summary>
public class OperationLogDto
{
    public long Id { get; set; }
    public int? MoldId { get; set; }
    public string? ProjectCode { get; set; }
    public string OperationType { get; set; } = string.Empty;
    public string OperationTypeName { get; set; } = string.Empty;
    public int? StatusFrom { get; set; }
    public string? StatusFromName { get; set; }
    public int? StatusTo { get; set; }
    public string? StatusToName { get; set; }
    public int? UsageCount { get; set; }
    public int? ReplaceCount { get; set; }
    public int? UsageDurationDays { get; set; }
    public string? MachineNo { get; set; }
    public int? OperatorId { get; set; }
    public string? OperatorAccount { get; set; }
    public string? OperatorName { get; set; }
    public string? IPAddress { get; set; }
    public string? Remark { get; set; }
    public DateTime OperatedAt { get; set; }
}

/// <summary>机台在位查询项。</summary>
public class MachineInUseDto
{
    public string MachineNo { get; set; } = string.Empty;
    public int MoldId { get; set; }
    public string ProjectCode { get; set; } = string.Empty;
    public string MoldName { get; set; } = string.Empty;
    public DateTime? OnMachineTime { get; set; }
    public int TotalUsageCount { get; set; }
}

/// <summary>登录审计查询项。</summary>
public class LoginLogDto
{
    public long Id { get; set; }
    public string Account { get; set; } = string.Empty;
    public string LoginType { get; set; } = string.Empty;
    public bool IsSuccess { get; set; }
    public string? IPAddress { get; set; }
    public string? Remark { get; set; }
    public DateTime OperatedAt { get; set; }
}

/// <summary>系统配置保存请求。</summary>
public class SystemConfigSaveRequest
{
    [Required, MaxLength(100)]
    public string ConfigKey { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? ConfigValue { get; set; }

    [MaxLength(200)]
    public string? Remark { get; set; }
}

/// <summary>资产分类生命周期配置 DTO。</summary>
public class AssetCategoryConfigDto
{
    public int Id { get; set; }
    public string CategoryDictKey { get; set; } = string.Empty;
    public string? CategoryName { get; set; }
    public string LifecycleType { get; set; } = string.Empty;
    public string LifecycleTypeName { get; set; } = string.Empty;
    public bool HasUsageCount { get; set; }
    public bool HasReplaceCount { get; set; }
    public bool HasDuration { get; set; }
    public string? AvailableOperations { get; set; }
    public int SortOrder { get; set; }
    public string? Remark { get; set; }

    /// <summary>可用操作的中文名称列表（由 AvailableOperations 解析）。</summary>
    public List<string> AvailableOperationNames =>
        (AvailableOperations ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(k => MoldLifeSys.Shared.Constants.OperationType.LabelOf(k))
            .ToList();
}

/// <summary>资产分类生命周期配置保存请求。</summary>
public class AssetCategoryConfigSaveRequest
{
    public int? Id { get; set; }

    [Required, MaxLength(100)]
    public string CategoryDictKey { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? CategoryName { get; set; }

    [Required, MaxLength(50)]
    public string LifecycleType { get; set; } = string.Empty;

    public bool HasUsageCount { get; set; }
    public bool HasReplaceCount { get; set; }
    public bool HasDuration { get; set; }

    [MaxLength(500)]
    public string? AvailableOperations { get; set; }

    public int SortOrder { get; set; } = 0;

    [MaxLength(200)]
    public string? Remark { get; set; }
}
