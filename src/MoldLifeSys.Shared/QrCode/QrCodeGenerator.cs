using QRCoder;
using MoldLifeSys.Shared.Constants;

namespace MoldLifeSys.Shared.QrCode;

/// <summary>
/// 二维码生成工具（基于 QRCoder 的跨平台 PngByteQRCode）。
/// 默认规格：512×512 像素左右（pixelsPerModule=20，二维码 25 模块左右），容错率 H(30%)，
/// 确保远距离低光环境识别率。本类不依赖 System.Drawing.Common，可在 Web 项目（跨平台）使用。
/// 需要直接得到 Bitmap 的桌面端可调用 <see cref="BuildContent"/> 后在桌面端项目中用 QRCode（System.Drawing）生成。
/// </summary>
public static class QrCodeGenerator
{
    /// <summary>解析容错级别字符为 QRCodeGenerator.ECCLevel。</summary>
    public static QRCodeGenerator.ECCLevel ParseEcc(string? level)
        => level?.ToUpperInvariant() switch
        {
            "L" => QRCodeGenerator.ECCLevel.L,
            "M" => QRCodeGenerator.ECCLevel.M,
            "Q" => QRCodeGenerator.ECCLevel.Q,
            "H" => QRCodeGenerator.ECCLevel.H,
            _  => QRCodeGenerator.ECCLevel.H,
        };

    /// <summary>
    /// 生成二维码内容字符串（URL 前缀 + 唯一码）。
    /// 注意：URL 前缀通常已含 ?code= 结尾，唯一码按 URL 规范转义后拼接到末尾。
    /// </summary>
    public static string BuildContent(string? urlPrefix, string? projectCode)
    {
        if (string.IsNullOrWhiteSpace(urlPrefix))
            urlPrefix = BusinessRules.DefaultQrCodeUrlPrefix;
        return urlPrefix + Uri.EscapeDataString(projectCode ?? string.Empty);
    }

    /// <summary>
    /// 生成二维码 PNG 字节流（跨平台，不依赖 System.Drawing）。
    /// </summary>
    /// <param name="content">二维码内容</param>
    /// <param name="pixelsPerModule">每模块像素数，默认 20，可保证输出像素 ≥ 400</param>
    /// <param name="eccLevel">容错级别 L/M/Q/H，默认 H(30%)</param>
    /// <param name="quietZoneAmount">静默区模块数（默认 4，QR 标准最小要求）</param>
    public static byte[] GeneratePng(string content, int pixelsPerModule = 20,
        string eccLevel = BusinessRules.DefaultQrCodeEccLevel, bool drawQuietZones = true)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(content, ParseEcc(eccLevel));
        var pngQrCode = new PngByteQRCode(qrData);
        return pngQrCode.GetGraphic(pixelsPerModule, drawQuietZones);
    }

    /// <summary>
    /// 生成二维码 PNG 字节流（按目标像素尺寸自适应选择 pixelsPerModule）。
    /// </summary>
    /// <param name="content">二维码内容</param>
    /// <param name="targetPixelSize">目标像素尺寸</param>
    /// <param name="eccLevel">容错级别 L/M/Q/H</param>
    /// <param name="drawQuietZones">是否绘制静默区，默认 true（标准 QR 要求）</param>
    public static byte[] GeneratePngBySize(string content, int targetPixelSize = BusinessRules.DefaultQrCodePixelSize,
        string eccLevel = BusinessRules.DefaultQrCodeEccLevel, bool drawQuietZones = true)
    {
        // 估算二维码模块数（v3 -> 29x29，v10 -> 57x57），保证 ≥25 模块
        int ppm = Math.Max(4, targetPixelSize / 29);
        return GeneratePng(content, ppm, eccLevel, drawQuietZones);
    }
}
