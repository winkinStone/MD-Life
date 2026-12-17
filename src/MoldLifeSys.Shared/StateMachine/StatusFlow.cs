using MoldLifeSys.Shared.Constants;

namespace MoldLifeSys.Shared.StateMachine;

/// <summary>
/// 状态流转规则。所有状态变更必须通过本规则校验，防止非法流转。
/// 规则矩阵参考《模具切刀全生命周期寿命管控系统技术方案》第 96-112 行。
/// </summary>
public static class StatusFlow
{
    /// <summary>每个状态可执行的合法操作集合。</summary>
    private static readonly IReadOnlyDictionary<int, HashSet<string>> AllowedOperations =
        new Dictionary<int, HashSet<string>>
        {
            [MoldStatus.InUse]            = new() { "OffMachine", "Replace" },                       // 上机使用中 -> 下机/更换
            [MoldStatus.OffPendingRepair] = new() { "OnMachine", "Repair", "ChangeBlade", "Scrap" }, // 下机待维修
            [MoldStatus.FactoryRepair]    = new() { "ConfirmRepair" },                              // 返厂维修中 -> 出库/确认
            [MoldStatus.SelfRepair]       = new() { "ConfirmRepair" },                              // 自主维修中 -> 出库/确认
            [MoldStatus.InStock]          = new() { "ConfirmRepair" },                              // 库存中 -> 出库
            [MoldStatus.ReadyToMount]     = new() { "OnMachine", "Repair", "ChangeBlade", "Scrap" }, // 预备上机
            [MoldStatus.Scrapped]         = new(),                                                  // 已报废 -> 无任何操作
        };

    /// <summary>判断当前状态下执行某操作是否合法。</summary>
    public static bool CanExecute(int currentStatus, string operation)
        => AllowedOperations.TryGetValue(currentStatus, out var ops) && ops.Contains(operation);

    /// <summary>上机操作的目标状态。</summary>
    public static int OnMachineTargetStatus => MoldStatus.InUse;

    /// <summary>下机操作的目标状态。</summary>
    public static int OffMachineTargetStatus => MoldStatus.OffPendingRepair;

    /// <summary>报废目标状态。</summary>
    public static int ScrapTargetStatus => MoldStatus.Scrapped;

    /// <summary>
    /// 返厂/维修选项 -> 目标状态映射。
    /// Supplier: 寄发供应商 -> FactoryRepair（返修次数 +1）
    /// Self:     自主维修     -> SelfRepair   （返修次数 +1）
    /// Store:    存入仓库     -> InStock      （返修次数不变）
    /// </summary>
    public static int RepairTargetStatus(string optionKey) => optionKey switch
    {
        "Supplier" => MoldStatus.FactoryRepair,
        "Self"     => MoldStatus.SelfRepair,
        "Store"    => MoldStatus.InStock,
        _ => throw new ArgumentException($"未知的维修选项：{optionKey}", nameof(optionKey)),
    };

    /// <summary>返厂/维修选项是否增加返修次数。</summary>
    public static bool RepairIncreasesCount(string optionKey)
        => optionKey == "Supplier" || optionKey == "Self";

    /// <summary>维修结果确认/出库 -> 预备上机。</summary>
    public static int ConfirmRepairTargetStatus => MoldStatus.ReadyToMount;

    /// <summary>换刀：状态保持触发时状态不变（用户确认的语义）。</summary>
    public static int ChangeBladeTargetStatus(int currentStatus) => currentStatus;

    /// <summary>列出某状态可执行的所有操作（用于前端按钮展示）。</summary>
    public static IReadOnlyCollection<string> ListOperations(int currentStatus)
        => AllowedOperations.TryGetValue(currentStatus, out var ops) ? ops : Array.Empty<string>();

    /// <summary>是否处于维修类状态（返厂/自主维修/库存），仅显示"维修结果确认/出库"按钮。</summary>
    public static bool IsRepairLikeState(int currentStatus)
        => currentStatus == MoldStatus.FactoryRepair
        || currentStatus == MoldStatus.SelfRepair
        || currentStatus == MoldStatus.InStock;
}
