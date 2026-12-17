using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.StateMachine;
using Xunit;

namespace MoldLifeSys.Tests;

/// <summary>
/// 状态流转规则单元测试。覆盖 [StatusFlow](../../src/MoldLifeSys.Shared/StateMachine/StatusFlow.cs) 的全部决策点。
/// </summary>
public class StatusFlowTests
{
    // ============ CanExecute 矩阵 ============

    [Theory]
    [InlineData(MoldStatus.InStock,          "ConfirmRepair", true)]  // 库存中 -> 出库
    [InlineData(MoldStatus.ReadyToMount,      "OnMachine",     true)]  // 预备上机 -> 上机
    [InlineData(MoldStatus.ReadyToMount,      "Repair",        true)]  // 预备上机 -> 维修
    [InlineData(MoldStatus.ReadyToMount,      "ChangeBlade",   true)]  // 预备上机 -> 换刀
    [InlineData(MoldStatus.ReadyToMount,      "Scrap",         true)]  // 预备上机 -> 报废
    [InlineData(MoldStatus.InUse,             "OffMachine",    true)]  // 上机使用中 -> 下机
    [InlineData(MoldStatus.OffPendingRepair,  "OnMachine",     true)]  // 下机待维修 -> 上机
    [InlineData(MoldStatus.OffPendingRepair,  "Repair",        true)]
    [InlineData(MoldStatus.OffPendingRepair,  "ChangeBlade",   true)]
    [InlineData(MoldStatus.OffPendingRepair,  "Scrap",         true)]
    [InlineData(MoldStatus.FactoryRepair,     "ConfirmRepair", true)]  // 返厂维修中 -> 确认
    [InlineData(MoldStatus.SelfRepair,        "ConfirmRepair", true)]  // 自主维修中 -> 确认
    public void CanExecute_AllowedTransition_ReturnsTrue(int status, string op, bool expected)
    {
        Assert.Equal(expected, StatusFlow.CanExecute(status, op));
    }

    [Theory]
    [InlineData(MoldStatus.InStock,          "OnMachine",  false)]   // 库存中不可直接上机
    [InlineData(MoldStatus.InStock,          "OffMachine", false)]   // 库存中不可下机
    [InlineData(MoldStatus.InStock,          "Repair",     false)]
    [InlineData(MoldStatus.InStock,          "ChangeBlade", false)]
    [InlineData(MoldStatus.InStock,          "Scrap",      false)]
    [InlineData(MoldStatus.InUse,            "OnMachine",  false)]   // 上机使用中不可再次上机
    [InlineData(MoldStatus.InUse,            "Repair",     false)]
    [InlineData(MoldStatus.InUse,            "ChangeBlade", false)]
    [InlineData(MoldStatus.InUse,            "Scrap",      false)]
    [InlineData(MoldStatus.InUse,            "ConfirmRepair", false)]
    [InlineData(MoldStatus.OffPendingRepair, "OffMachine", false)]   // 下机待维修不可再下机
    [InlineData(MoldStatus.OffPendingRepair, "ConfirmRepair", false)] // 下机待维修不可确认维修结果
    [InlineData(MoldStatus.FactoryRepair,     "OnMachine",  false)]   // 返厂维修中不可上机
    [InlineData(MoldStatus.FactoryRepair,     "Repair",     false)]
    [InlineData(MoldStatus.FactoryRepair,     "ChangeBlade", false)]
    [InlineData(MoldStatus.FactoryRepair,     "Scrap",      false)]
    [InlineData(MoldStatus.SelfRepair,       "OnMachine",  false)]
    [InlineData(MoldStatus.SelfRepair,        "Repair",     false)]
    [InlineData(MoldStatus.SelfRepair,        "ChangeBlade", false)]
    [InlineData(MoldStatus.SelfRepair,        "Scrap",      false)]
    [InlineData(MoldStatus.Scrapped,         "OnMachine",  false)]   // 已报废：所有操作均禁止
    [InlineData(MoldStatus.Scrapped,         "OffMachine", false)]
    [InlineData(MoldStatus.Scrapped,         "Repair",     false)]
    [InlineData(MoldStatus.Scrapped,         "ConfirmRepair", false)]
    [InlineData(MoldStatus.Scrapped,         "ChangeBlade", false)]
    [InlineData(MoldStatus.Scrapped,         "Scrap",      false)]
    public void CanExecute_ForbiddenTransition_ReturnsFalse(int status, string op, bool expected)
    {
        Assert.Equal(expected, StatusFlow.CanExecute(status, op));
    }

    // ============ 未知操作 / 未知状态 ============

    [Fact]
    public void CanExecute_UnknownOperation_ReturnsFalse()
    {
        Assert.False(StatusFlow.CanExecute(MoldStatus.ReadyToMount, "UnknownOp"));
    }

    [Fact]
    public void CanExecute_UnknownStatus_ReturnsFalse()
    {
        // 状态 99 不存在
        Assert.False(StatusFlow.CanExecute(99, "OnMachine"));
    }

    [Fact]
    public void CanExecute_NullOrEmptyOperation_ReturnsFalse()
    {
        Assert.False(StatusFlow.CanExecute(MoldStatus.ReadyToMount, ""));
    }

    // ============ 目标状态常量 ============

    [Fact]
    public void OnMachineTargetStatus_IsInUse()
        => Assert.Equal(MoldStatus.InUse, StatusFlow.OnMachineTargetStatus);

    [Fact]
    public void OffMachineTargetStatus_IsOffPendingRepair()
        => Assert.Equal(MoldStatus.OffPendingRepair, StatusFlow.OffMachineTargetStatus);

    [Fact]
    public void ScrapTargetStatus_IsScrapped()
        => Assert.Equal(MoldStatus.Scrapped, StatusFlow.ScrapTargetStatus);

    [Fact]
    public void ConfirmRepairTargetStatus_IsReadyToMount()
        => Assert.Equal(MoldStatus.ReadyToMount, StatusFlow.ConfirmRepairTargetStatus);

    // ============ 维修选项 ============

    [Theory]
    [InlineData("Supplier",  MoldStatus.FactoryRepair)]
    [InlineData("Self",       MoldStatus.SelfRepair)]
    [InlineData("Store",      MoldStatus.InStock)]
    public void RepairTargetStatus_KnownOption_ReturnsCorrectStatus(string option, int expected)
        => Assert.Equal(expected, StatusFlow.RepairTargetStatus(option));

    [Theory]
    [InlineData("supplier")]   // 大小写敏感：小写 supplier 不匹配 Supplier
    [InlineData("self")]
    [InlineData("store")]
    [InlineData("Other")]
    [InlineData("")]
    [InlineData("XYZ")]
    public void RepairTargetStatus_InvalidOption_Throws(string? option)
    {
        Assert.Throws<ArgumentException>(() => StatusFlow.RepairTargetStatus(option!));
    }

    [Theory]
    [InlineData("Supplier", true)]   // 寄发供应商 -> +1 返修次数
    [InlineData("Self",     true)]   // 自主维修 -> +1 返修次数
    [InlineData("Store",    false)]  // 存入仓库 -> 不增加
    public void RepairIncreasesCount_ChecksCorrectly(string option, bool expected)
        => Assert.Equal(expected, StatusFlow.RepairIncreasesCount(option));

    // ============ 换刀状态保持 ============

    [Theory]
    [InlineData(MoldStatus.ReadyToMount)]
    [InlineData(MoldStatus.OffPendingRepair)]
    public void ChangeBladeTargetStatus_PreservesCurrentStatus(int current)
        => Assert.Equal(current, StatusFlow.ChangeBladeTargetStatus(current));

    // ============ ListOperations ============

    [Fact]
    public void ListOperations_Scrapped_ReturnsEmpty()
        => Assert.Empty(StatusFlow.ListOperations(MoldStatus.Scrapped));

    [Fact]
    public void ListOperations_ReadyToMount_ReturnsAllFour()
    {
        var ops = StatusFlow.ListOperations(MoldStatus.ReadyToMount);
        Assert.Equal(4, ops.Count);
        Assert.Contains("OnMachine", ops);
        Assert.Contains("Repair", ops);
        Assert.Contains("ChangeBlade", ops);
        Assert.Contains("Scrap", ops);
    }

    [Fact]
    public void ListOperations_UnknownStatus_ReturnsEmpty()
        => Assert.Empty(StatusFlow.ListOperations(99));

    // ============ IsRepairLikeState ============

    [Theory]
    [InlineData(MoldStatus.FactoryRepair,    true)]
    [InlineData(MoldStatus.SelfRepair,       true)]
    [InlineData(MoldStatus.InStock,          true)]   // 库存也算（出库走同一接口）
    [InlineData(MoldStatus.ReadyToMount,     false)]
    [InlineData(MoldStatus.InUse,            false)]
    [InlineData(MoldStatus.OffPendingRepair, false)]
    [InlineData(MoldStatus.Scrapped,         false)]
    public void IsRepairLikeState_ChecksCorrectly(int status, bool expected)
        => Assert.Equal(expected, StatusFlow.IsRepairLikeState(status));
}
