namespace MoldLifeSys.Shared.Constants;

/// <summary>
/// 模具状态枚举（全系统统一）。
/// </summary>
public static class MoldStatus
{
    public const int InStock = 0;          // 库存中
    public const int ReadyToMount = 1;     // 预备上机
    public const int InUse = 2;            // 上机使用中
    public const int OffPendingRepair = 3; // 下机待维修
    public const int FactoryRepair = 4;    // 返厂维修中
    public const int SelfRepair = 5;       // 自主维修中
    public const int Scrapped = 6;         // 已报废

    public static readonly IReadOnlyDictionary<int, string> All = new Dictionary<int, string>
    {
        [InStock]          = "库存中",
        [ReadyToMount]     = "预备上机",
        [InUse]            = "上机使用中",
        [OffPendingRepair] = "下机待维修",
        [FactoryRepair]    = "返厂维修中",
        [SelfRepair]       = "自主维修中",
        [Scrapped]         = "已报废",
    };

    public static string NameOf(int status) => All.TryGetValue(status, out var n) ? n : $"未知({status})";
}
