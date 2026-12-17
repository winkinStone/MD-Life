namespace MoldLifeSys.Shared.Constants;

/// <summary>
/// 操作日志类型常量。写入 OperationLog.OperationType 字段。
/// </summary>
public static class OperationType
{
    public const string CreateMold    = "CreateMold";    // 建档
    public const string UpdateMold    = "UpdateMold";    // 修改基础信息
    public const string OnMachine     = "OnMachine";     // 上机
    public const string OffMachine    = "OffMachine";    // 下机
    public const string Repair        = "Repair";        // 返厂/维修（含寄发供应商、自主维修、存入仓库）
    public const string ChangeBlade   = "ChangeBlade";   // 换刀（重置次数）
    public const string Scrap         = "Scrap";         // 报废
    public const string ConfirmRepair = "ConfirmRepair"; // 维修结果确认/出库 -> 预备上机
    public const string Replace       = "Replace";       // 更换（易损件专用，不改变状态，更换次数+1）
    public const string QueryHistory  = "QueryHistory";  // 履历查询（可选记录）

    /// <summary>操作类型 -> 中文名称映射（供履历展示）。</summary>
    public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        [CreateMold]    = "建档",
        [UpdateMold]    = "修改",
        [OnMachine]     = "上机",
        [OffMachine]    = "下机",
        [Repair]        = "维修",
        [ConfirmRepair] = "维修确认",
        [ChangeBlade]   = "换刀",
        [Scrap]         = "报废",
        [Replace]       = "更换",
        [QueryHistory]  = "履历查询",
    };

    /// <summary>获取操作类型中文名，未配置时回退原值。</summary>
    public static string LabelOf(string? opType)
        => opType is not null && Labels.TryGetValue(opType, out var l) ? l : (opType ?? string.Empty);
}
