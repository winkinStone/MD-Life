using MoldLifeSys.Shared.Constants;
using Xunit;

namespace MoldLifeSys.Tests;

/// <summary>
/// 模具状态常量与业务规则常量单元测试。
/// </summary>
public class MoldStatusConstantsTests
{
    [Theory]
    [InlineData(MoldStatus.InStock,          "库存中")]
    [InlineData(MoldStatus.ReadyToMount,     "预备上机")]
    [InlineData(MoldStatus.InUse,            "上机使用中")]
    [InlineData(MoldStatus.OffPendingRepair,"下机待维修")]
    [InlineData(MoldStatus.FactoryRepair,    "返厂维修中")]
    [InlineData(MoldStatus.SelfRepair,       "自主维修中")]
    [InlineData(MoldStatus.Scrapped,         "已报废")]
    public void NameOf_KnownStatus_ReturnsChineseName(int status, string expected)
        => Assert.Equal(expected, MoldStatus.NameOf(status));

    [Fact]
    public void NameOf_UnknownStatus_ReturnsFallbackWithNumber()
    {
        var name = MoldStatus.NameOf(99);
        Assert.Contains("99", name);
        Assert.Contains("未知", name);
    }

    [Fact]
    public void All_ContainsExactly7Statuses()
        => Assert.Equal(7, MoldStatus.All.Count);

    [Fact]
    public void All_ContainsAllExpectedStatusCodes()
    {
        Assert.Contains(0, MoldLifeSys.Shared.Constants.MoldStatus.All.Keys);
        Assert.Contains(1, MoldLifeSys.Shared.Constants.MoldStatus.All.Keys);
        Assert.Contains(2, MoldLifeSys.Shared.Constants.MoldStatus.All.Keys);
        Assert.Contains(3, MoldLifeSys.Shared.Constants.MoldStatus.All.Keys);
        Assert.Contains(4, MoldLifeSys.Shared.Constants.MoldStatus.All.Keys);
        Assert.Contains(5, MoldLifeSys.Shared.Constants.MoldStatus.All.Keys);
        Assert.Contains(6, MoldLifeSys.Shared.Constants.MoldStatus.All.Keys);
    }

    [Fact]
    public void StatusNumbers_AreSequential0To6()
    {
        Assert.Equal(0, MoldStatus.InStock);
        Assert.Equal(1, MoldStatus.ReadyToMount);
        Assert.Equal(2, MoldStatus.InUse);
        Assert.Equal(3, MoldStatus.OffPendingRepair);
        Assert.Equal(4, MoldStatus.FactoryRepair);
        Assert.Equal(5, MoldStatus.SelfRepair);
        Assert.Equal(6, MoldStatus.Scrapped);
    }
}

public class BusinessRulesConstantsTests
{
    [Fact]
    public void Defaults_MatchRequirements()
    {
        Assert.Equal(100,  BusinessRules.SingleUsageLimit);    // 单次上限 100 万次
        Assert.Equal(1200, BusinessRules.TotalUsageLimit);     // 总上限 1200 万次
        Assert.Equal(80,   BusinessRules.WarningThreshold);    // 预警阈值 80 万次
    }

    [Fact]
    public void QrCodeDefaults_AreSetCorrectly()
    {
        Assert.Equal("https://your-domain.com/mold/life?code=", BusinessRules.DefaultQrCodeUrlPrefix);
        Assert.Equal(512, BusinessRules.DefaultQrCodePixelSize);
        Assert.Equal("H", BusinessRules.DefaultQrCodeEccLevel);
    }

    [Fact]
    public void DefaultSavePath_IsWindowsAbsolutePath()
        => Assert.StartsWith("C:\\", BusinessRules.DefaultQrCodeSavePath);
}

public class UserRoleConstantsTests
{
    [Fact]
    public void Roles_AreSequential0To2()
    {
        Assert.Equal(0, UserRole.Operator);
        Assert.Equal(1, UserRole.Admin);
        Assert.Equal(2, UserRole.Authorized);
    }

    [Fact]
    public void CanAdmin_AdminAndAuthorized_ReturnTrue()
    {
        Assert.True(UserRole.CanAdmin(UserRole.Admin));
        Assert.True(UserRole.CanAdmin(UserRole.Authorized));
        Assert.False(UserRole.CanAdmin(UserRole.Operator));
    }

    [Fact]
    public void NameOf_KnownRoles_ReturnChineseNames()
    {
        Assert.Equal("普通用户", UserRole.NameOf(UserRole.Operator));
        Assert.Equal("管理员",   UserRole.NameOf(UserRole.Admin));
        Assert.Equal("授权账号", UserRole.NameOf(UserRole.Authorized));
    }
}

public class DictTypesConstantsTests
{
    [Fact]
    public void KnownTypes_AreNotEmpty()
    {
        Assert.False(string.IsNullOrEmpty(DictTypes.MachineNo));
        Assert.False(string.IsNullOrEmpty(DictTypes.Manufacturer));
        Assert.False(string.IsNullOrEmpty(DictTypes.Polarity));
        Assert.False(string.IsNullOrEmpty(DictTypes.Category));
        Assert.False(string.IsNullOrEmpty(DictTypes.OffReason));
        Assert.False(string.IsNullOrEmpty(DictTypes.RepairNote));
    }

    [Fact]
    public void All_ContainsExactly6Types()
        => Assert.Equal(6, DictTypes.All.Count);

    [Fact]
    public void All_ContainsAllExpectedTypes()
    {
        Assert.Contains(DictTypes.MachineNo,   DictTypes.All);
        Assert.Contains(DictTypes.Manufacturer, DictTypes.All);
        Assert.Contains(DictTypes.Polarity,    DictTypes.All);
        Assert.Contains(DictTypes.Category,    DictTypes.All);
        Assert.Contains(DictTypes.OffReason,   DictTypes.All);
        Assert.Contains(DictTypes.RepairNote,  DictTypes.All);
    }
}
