namespace MoldLifeSys.Shared.Constants;

/// <summary>
/// 业务规则常量（与数据库 SystemConfig 默认值一致，运行时优先取 SystemConfig）。
/// 单位：万次。
/// </summary>
public static class BusinessRules
{
    /// <summary>单轮上机最大使用次数（万次）。</summary>
    public const int SingleUsageLimit = 100;

    /// <summary>模具总累计使用次数上限（万次）。</summary>
    public const int TotalUsageLimit = 1200;

    /// <summary>前次使用次数预警阈值（万次）。</summary>
    public const int WarningThreshold = 80;

    /// <summary>二维码 URL 前缀（默认占位，需在配置中替换为实际域名）。</summary>
    public const string DefaultQrCodeUrlPrefix = "https://your-domain.com/mold/life?code=";

    /// <summary>二维码默认像素尺寸（边长）。</summary>
    public const int DefaultQrCodePixelSize = 512;

    /// <summary>二维码默认容错级别：L/M/Q/H。</summary>
    public const string DefaultQrCodeEccLevel = "H";

    /// <summary>二维码图片默认本地保存目录。</summary>
    public const string DefaultQrCodeSavePath = @"C:\模具二维码";
}
