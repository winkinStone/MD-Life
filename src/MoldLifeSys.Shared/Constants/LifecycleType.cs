namespace MoldLifeSys.Shared.Constants;

/// <summary>
/// 资产分类生命周期类型常量（对应 dbo.AssetCategoryConfig.LifecycleType）。
/// 不同资产分类可配置不同的生命周期，以支持模具、易损件等多种台账管控场景。
/// </summary>
public static class LifecycleType
{
    /// <summary>模具完整生命周期：上机/下机/维修/确认/换刀/报废，有使用次数。</summary>
    public const string MoldFull = "MoldFull";

    /// <summary>易损件简化生命周期：安装/更换/停用，有更换次数与使用时长。</summary>
    public const string ConsumableSimple = "ConsumableSimple";

    /// <summary>自定义生命周期（预留扩展）。</summary>
    public const string Custom = "Custom";

    /// <summary>所有生命周期类型。</summary>
    public static readonly IReadOnlyList<string> All = new[] { MoldFull, ConsumableSimple, Custom };

    /// <summary>生命周期类型 -> 中文标签映射。</summary>
    public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        [MoldFull]         = "模具完整生命周期",
        [ConsumableSimple] = "易损件简化生命周期",
        [Custom]           = "自定义",
    };

    public static string LabelOf(string? type) => type is not null && Labels.TryGetValue(type, out var l) ? l : (type ?? string.Empty);
}
