namespace MoldLifeSys.Shared.Constants;

/// <summary>
/// 字典类型常量（对应 dbo.Dictionary.DictType）。
/// </summary>
public static class DictTypes
{
    public const string Manufacturer = "Manufacturer"; // 制造公司
    public const string Polarity     = "Polarity";     // 正负极
    public const string Category     = "Category";     // 模具分类
    public const string MachineNo    = "MachineNo";    // 机台号
    public const string OffReason    = "OffReason";    // 下机原因
    public const string RepairNote   = "RepairNote";   // 返修备注/去向

    /// <summary>所有字典类型常量数组。</summary>
    public static readonly IReadOnlyList<string> All = new[]
    {
        Manufacturer, Polarity, Category, MachineNo, OffReason, RepairNote,
    };

    /// <summary>
    /// 字典类型 -> 中文标签映射（单一来源，供 UI 显示使用）。
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        [Manufacturer] = "制造公司",
        [Polarity]     = "正负极",
        [Category]     = "资产分类",
        [MachineNo]    = "机台号",
        [OffReason]    = "下机原因",
        [RepairNote]   = "返修备注/去向",
    };

    /// <summary>按类型获取中文标签，未配置时回退为类型原值。</summary>
    public static string LabelOf(string? type) => type is not null && Labels.TryGetValue(type, out var l) ? l : (type ?? string.Empty);
}
