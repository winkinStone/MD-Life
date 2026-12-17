using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.QrCode;
using QRCoder;
using Xunit;

namespace MoldLifeSys.Tests;

/// <summary>
/// 二维码生成工具单元测试。覆盖 [QrCodeGenerator](../../src/MoldLifeSys.Shared/QrCode/QrCodeGenerator.cs)。
/// </summary>
public class QrCodeGeneratorTests
{
    // ============ ParseEcc ============

    [Theory]
    [InlineData("L", QRCodeGenerator.ECCLevel.L)]
    [InlineData("M", QRCodeGenerator.ECCLevel.M)]
    [InlineData("Q", QRCodeGenerator.ECCLevel.Q)]
    [InlineData("H", QRCodeGenerator.ECCLevel.H)]
    public void ParseEcc_ValidLevel_ReturnsCorrectEnum(string level, QRCodeGenerator.ECCLevel expected)
        => Assert.Equal(expected, QrCodeGenerator.ParseEcc(level));

    [Theory]
    [InlineData("l", QRCodeGenerator.ECCLevel.L)]   // 小写经 ToUpper 后匹配 L
    [InlineData("h", QRCodeGenerator.ECCLevel.H)]   // 小写经 ToUpper 后匹配 H
    [InlineData("m", QRCodeGenerator.ECCLevel.M)]
    [InlineData("q", QRCodeGenerator.ECCLevel.Q)]
    public void ParseEcc_LowercaseValidLevel_ReturnsCorrespondingLevel(string level, QRCodeGenerator.ECCLevel expected)
        => Assert.Equal(expected, QrCodeGenerator.ParseEcc(level));

    [Theory]
    [InlineData("HIGH")]
    [InlineData("invalid")]
    [InlineData(null)]
    [InlineData("")]
    public void ParseEcc_InvalidLevel_ReturnsH(string? level)
        => Assert.Equal(QRCodeGenerator.ECCLevel.H, QrCodeGenerator.ParseEcc(level));

    // ============ BuildContent ============

    [Fact]
    public void BuildContent_WithPrefixAndCode_ReturnsConcatenatedUrl()
    {
        var content = QrCodeGenerator.BuildContent(
            "https://example.com/mold/life?code=", "TEST001");
        Assert.Equal("https://example.com/mold/life?code=TEST001", content);
    }

    [Fact]
    public void BuildContent_NullPrefix_UsesDefaultPrefix()
    {
        var content = QrCodeGenerator.BuildContent(null, "TEST001");
        Assert.StartsWith(BusinessRules.DefaultQrCodeUrlPrefix, content);
        Assert.EndsWith("TEST001", content);
    }

    [Fact]
    public void BuildContent_EmptyPrefix_UsesDefaultPrefix()
    {
        var content = QrCodeGenerator.BuildContent("", "TEST001");
        Assert.StartsWith(BusinessRules.DefaultQrCodeUrlPrefix, content);
    }

    [Fact]
    public void BuildContent_WhitespacePrefix_UsesDefaultPrefix()
    {
        var content = QrCodeGenerator.BuildContent("   ", "TEST001");
        Assert.StartsWith(BusinessRules.DefaultQrCodeUrlPrefix, content);
    }

    [Fact]
    public void BuildContent_NullCode_AppendsEmptyString()
    {
        var content = QrCodeGenerator.BuildContent("https://example.com/?code=", null);
        Assert.Equal("https://example.com/?code=", content);
    }

    [Fact]
    public void BuildContent_SpecialCharsInCode_AreUrlEscaped()
    {
        var content = QrCodeGenerator.BuildContent("https://example.com/?code=", "MOLD 0001");
        // 空格应被转义为 %20
        Assert.Contains("MOLD%20", content);
        Assert.DoesNotContain("MOLD 0001", content);
    }

    [Fact]
    public void BuildContent_WithChineseCode_EscapesChineseChars()
    {
        var content = QrCodeGenerator.BuildContent("https://example.com/?code=", "模具001");
        // 中文应被 URL 编码
        Assert.DoesNotContain("模具", content);
        Assert.StartsWith("https://example.com/?code=", content);
    }

    // ============ GeneratePng ============

    [Fact]
    public void GeneratePng_ValidContent_ReturnsNonEmptyPngBytes()
    {
        var bytes = QrCodeGenerator.GeneratePng("https://example.com/?code=TEST001");
        Assert.NotNull(bytes);
        Assert.NotEmpty(bytes);
        // PNG 文件头: 89 50 4E 47 0D 0A 1A 0A
        Assert.Equal(0x89, bytes[0]);
        Assert.Equal(0x50, bytes[1]);
        Assert.Equal(0x4E, bytes[2]);
        Assert.Equal(0x47, bytes[3]);
    }

    [Fact]
    public void GeneratePng_LargePixelsPerModule_ProducesLargerImage()
    {
        var small = QrCodeGenerator.GeneratePng("TEST001", pixelsPerModule: 4);
        var large = QrCodeGenerator.GeneratePng("TEST001", pixelsPerModule: 20);
        Assert.True(large.Length > small.Length);
    }

    [Fact]
    public void GeneratePng_DifferentEccLevels_AllSucceed()
    {
        foreach (var ecc in new[] { "L", "M", "Q", "H" })
        {
            var bytes = QrCodeGenerator.GeneratePng("TEST001", eccLevel: ecc);
            Assert.NotEmpty(bytes);
        }
    }

    [Fact]
    public void GeneratePng_EmptyContent_StillGeneratesValidPng()
    {
        var bytes = QrCodeGenerator.GeneratePng("");
        Assert.NotEmpty(bytes);
        Assert.Equal(0x89, bytes[0]);
    }

    // ============ GeneratePngBySize ============

    [Fact]
    public void GeneratePngBySize_Default512_ReturnsValidPng()
    {
        var bytes = QrCodeGenerator.GeneratePngBySize("TEST001");
        Assert.NotEmpty(bytes);
        Assert.Equal(0x89, bytes[0]);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(400)]
    [InlineData(512)]
    [InlineData(1024)]
    public void GeneratePngBySize_VariousSizes_AllSucceed(int size)
    {
        var bytes = QrCodeGenerator.GeneratePngBySize("TEST001", targetPixelSize: size);
        Assert.NotEmpty(bytes);
    }

    [Fact]
    public void GeneratePngBySize_TooSmallSize_StillGeneratesValidPng()
    {
        // 过小尺寸应通过 Math.Max(4, ...) 兜底
        var bytes = QrCodeGenerator.GeneratePngBySize("TEST001", targetPixelSize: 10);
        Assert.NotEmpty(bytes);
    }
}
