using Microsoft.EntityFrameworkCore;
using Moq;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Shared.Entities;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;
using Xunit;

namespace MoldLifeSys.Tests;

/// <summary>
/// MoldService 业务逻辑集成测试。使用 EF Core InMemory 数据库与 Moq 模拟依赖服务。
/// 覆盖 [MoldService](../../src/MoldLifeSys.Web/Services/IMoldService.cs) 全部状态流转操作。
/// </summary>
public class MoldServiceTests : IDisposable
{
    private readonly MoldLifeDbContext _db;
    private readonly Mock<IDictionaryService> _dictMock;
    private readonly Mock<IAuthService> _authMock;
    private readonly Mock<ISystemConfigService> _sysCfgMock;
    private readonly Mock<IAssetCategoryConfigService> _catCfgMock;
    private readonly IOperationLogService _logSvc;
    private readonly MoldService _service;

    public MoldServiceTests()
    {
        var options = new DbContextOptionsBuilder<MoldLifeDbContext>()
            .UseInMemoryDatabase(databaseName: $"MoldLifeTest_{Guid.NewGuid():N}")
            .Options;
        _db = new MoldLifeDbContext(options);

        _dictMock = new Mock<IDictionaryService>();
        _dictMock.Setup(x => x.GetNameMapAsync(It.IsAny<string>()))
            .ReturnsAsync(new Dictionary<int, string>());
        _dictMock.Setup(x => x.GetKeyMapAsync(It.IsAny<string>()))
            .ReturnsAsync(new Dictionary<int, string>());

        _authMock = new Mock<IAuthService>();
        _authMock.Setup(x => x.VerifyAdminPasswordAsync(It.IsAny<int>(), It.IsAny<string>()))
            .ReturnsAsync(new SysUser { Id = 1, Account = "admin", Role = UserRole.Admin });

        _sysCfgMock = new Mock<ISystemConfigService>();
        _sysCfgMock.Setup(x => x.GetBusinessRulesAsync())
            .ReturnsAsync(new BusinessRuleValues
            {
                SingleUsageLimit = BusinessRules.SingleUsageLimit,
                TotalUsageLimit = BusinessRules.TotalUsageLimit,
                WarningThreshold = BusinessRules.WarningThreshold,
            });
        _sysCfgMock.Setup(x => x.GetQrCodeConfigAsync())
            .ReturnsAsync(new QrCodeValues());

        // 默认分类配置：未配置时回退为模具全生命周期
        _catCfgMock = new Mock<IAssetCategoryConfigService>();
        _catCfgMock.Setup(x => x.GetByCategoryKeyAsync(It.IsAny<string?>()))
            .ReturnsAsync((AssetCategoryConfigDto?)null);
        _catCfgMock.Setup(x => x.GetAvailableOperationsAsync(It.IsAny<string?>()))
            .ReturnsAsync(new List<string> { "OnMachine", "OffMachine", "Repair", "ConfirmRepair", "ChangeBlade", "Scrap" });

        // 使用真实 OperationLogService，写入 InMemory db
        _logSvc = new OperationLogService(_db);

        _service = new MoldService(_db, _dictMock.Object, _logSvc, _authMock.Object, _sysCfgMock.Object, _catCfgMock.Object);
    }

    public void Dispose()
    {
        _db.Dispose();
        GC.SuppressFinalize(this);
    }

    // ============ 辅助 ============

    private static CurrentUser AdminUser() => new()
    {
        Id = 1,
        Account = "admin",
        UserName = "系统管理员",
        Role = UserRole.Admin,
        IPAddress = "127.0.0.1",
    };

    private async Task<Mold> SeedMoldAsync(int status = MoldStatus.InStock,
        int totalUsage = 0, int lastUsage = 0, string? machineNo = null)
    {
        var mold = new Mold
        {
            ProjectCode = $"TEST-{Guid.NewGuid():N}".Substring(0, 12),
            MoldName = "测试模具",
            FactoryDate = DateTime.UtcNow,
            CurrentStatus = status,
            TotalUsageCount = totalUsage,
            LastUsageCount = lastUsage,
            CurrentMachineNo = machineNo,
        };
        _db.Molds.Add(mold);
        await _db.SaveChangesAsync();
        return mold;
    }

    // ============ SaveAsync ============

    [Fact]
    public async Task SaveAsync_ByAuthorizedUser_CreatesMold()
    {
        var user = new CurrentUser { Id = 2, Account = "creator", Role = UserRole.Authorized };
        var req = new MoldSaveRequest
        {
            ProjectCode = "NEW-001",
            MoldName = "新模具",
            FactoryDate = DateTime.UtcNow,
        };
        var dto = await _service.SaveAsync(req, user);
        Assert.Equal("NEW-001", dto.ProjectCode);
        Assert.Equal(MoldStatus.InStock, dto.CurrentStatus);
        Assert.Equal(0, dto.TotalUsageCount);
    }

    [Fact]
    public async Task SaveAsync_ByNormalUser_ThrowsForbidden()
    {
        var user = new CurrentUser { Id = 3, Account = "op", Role = UserRole.Operator };
        var req = new MoldSaveRequest { ProjectCode = "X", MoldName = "Y", FactoryDate = DateTime.UtcNow };
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.SaveAsync(req, user));
    }

    [Fact]
    public async Task SaveAsync_SameProjectCodeTwice_PerformsUpdateInsteadOfDuplicate()
    {
        // EF Core InMemory 不强制唯一约束，SaveAsync 中存在同 ProjectCode 的实体则走更新分支
        // 真实 SQL Server 的唯一约束异常由集成测试覆盖（参见《数据库设计文档》第 5 节）
        var user = AdminUser();
        var req = new MoldSaveRequest
        {
            ProjectCode = "DUP-001",
            MoldName = "模具1",
            FactoryDate = DateTime.UtcNow,
        };
        var dto1 = await _service.SaveAsync(req, user);
        Assert.Equal("模具1", dto1.MoldName);

        req.MoldName = "模具1-更新";
        var dto2 = await _service.SaveAsync(req, user);
        Assert.Equal(dto1.Id, dto2.Id);              // 同一条记录
        Assert.Equal("模具1-更新", dto2.MoldName);
        Assert.Equal(1, await _db.Molds.CountAsync()); // 不会产生重复
    }

    // ============ OnMachineAsync ============

    [Fact]
    public async Task OnMachine_FromReadyToMount_TransitionsToInUse()
    {
        var mold = await SeedMoldAsync(MoldStatus.ReadyToMount);
        // 机台号字典中存在该机台
        _dictMock.Setup(x => x.ListByTypeAsync(DictTypes.MachineNo))
            .ReturnsAsync(new List<DictionaryDto>
            {
                new() { Id = 1, DictKey = "M01", DictValue = "M01" },
            });

        var req = new OnMachineRequest { MachineNo = "M01", WarningConfirmed = false };
        var dto = await _service.OnMachineAsync(mold.Id, req, AdminUser());

        Assert.Equal(MoldStatus.InUse, dto.CurrentStatus);
        Assert.Equal("M01", dto.CurrentMachineNo);
        Assert.Equal(1, dto.TotalOnMachineCount);
    }

    [Fact]
    public async Task OnMachine_FromInStock_FailsWithWrongStatus()
    {
        var mold = await SeedMoldAsync(MoldStatus.InStock);
        var req = new OnMachineRequest { MachineNo = "M01" };
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.OnMachineAsync(mold.Id, req, AdminUser()));
    }

    [Fact]
    public async Task OnMachine_TotalUsageAtLimit_Throws()
    {
        var mold = await SeedMoldAsync(MoldStatus.ReadyToMount, totalUsage: BusinessRules.TotalUsageLimit);
        var req = new OnMachineRequest { MachineNo = "M01" };
        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.OnMachineAsync(mold.Id, req, AdminUser()));
        Assert.Contains("总使用次数已达上限", ex.Message);
    }

    [Fact]
    public async Task OnMachine_MachineNotInDict_Throws()
    {
        var mold = await SeedMoldAsync(MoldStatus.ReadyToMount);
        _dictMock.Setup(x => x.ListByTypeAsync(DictTypes.MachineNo))
            .ReturnsAsync(new List<DictionaryDto> { new() { DictKey = "M01" } });

        var req = new OnMachineRequest { MachineNo = "UNKNOWN-MACHINE" };
        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.OnMachineAsync(mold.Id, req, AdminUser()));
        Assert.Contains("不在字典中", ex.Message);
    }

    [Fact]
    public async Task OnMachine_LastUsageOverWarning_ThrowsAppException1001()
    {
        var mold = await SeedMoldAsync(MoldStatus.ReadyToMount, lastUsage: 90);  // 90 > 80 阈值
        _dictMock.Setup(x => x.ListByTypeAsync(DictTypes.MachineNo))
            .ReturnsAsync(new List<DictionaryDto> { new() { DictKey = "M01" } });

        var req = new OnMachineRequest { MachineNo = "M01", WarningConfirmed = false };
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            _service.OnMachineAsync(mold.Id, req, AdminUser()));
        Assert.Equal(1001, ex.Code);
    }

    [Fact]
    public async Task OnMachine_WithWarningConfirmed_Succeeds()
    {
        var mold = await SeedMoldAsync(MoldStatus.ReadyToMount, lastUsage: 90);
        _dictMock.Setup(x => x.ListByTypeAsync(DictTypes.MachineNo))
            .ReturnsAsync(new List<DictionaryDto> { new() { DictKey = "M01" } });

        var req = new OnMachineRequest { MachineNo = "M01", WarningConfirmed = true };
        var dto = await _service.OnMachineAsync(mold.Id, req, AdminUser());
        Assert.Equal(MoldStatus.InUse, dto.CurrentStatus);
    }

    // ============ OffMachineAsync ============

    [Fact]
    public async Task OffMachine_FromInUse_TransitionsToOffPendingRepair()
    {
        var mold = await SeedMoldAsync(MoldStatus.InUse, machineNo: "M01");
        var req = new OffMachineRequest { UsageCount = 30, Reason = "正常下机" };
        var dto = await _service.OffMachineAsync(mold.Id, req, AdminUser());

        Assert.Equal(MoldStatus.OffPendingRepair, dto.CurrentStatus);
        Assert.Equal(30, dto.TotalUsageCount);
        Assert.Equal(30, dto.LastUsageCount);
        Assert.Equal(1, dto.TotalOffMachineCount);
        Assert.Null(dto.CurrentMachineNo);
    }

    [Fact]
    public async Task OffMachine_ExceedsSingleLimit_Throws()
    {
        var mold = await SeedMoldAsync(MoldStatus.InUse, machineNo: "M01");
        var req = new OffMachineRequest { UsageCount = BusinessRules.SingleUsageLimit + 1, Reason = "超限" };
        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.OffMachineAsync(mold.Id, req, AdminUser()));
        Assert.Contains("单次使用次数不能超过", ex.Message);
    }

    [Fact]
    public async Task OffMachine_NegativeUsage_Throws()
    {
        var mold = await SeedMoldAsync(MoldStatus.InUse, machineNo: "M01");
        var req = new OffMachineRequest { UsageCount = -1, Reason = "负数" };
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.OffMachineAsync(mold.Id, req, AdminUser()));
    }

    [Fact]
    public async Task OffMachine_EmptyReason_Throws()
    {
        var mold = await SeedMoldAsync(MoldStatus.InUse, machineNo: "M01");
        var req = new OffMachineRequest { UsageCount = 10, Reason = "" };
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.OffMachineAsync(mold.Id, req, AdminUser()));
    }

    [Fact]
    public async Task OffMachine_FromReadyToMount_Fails()
    {
        var mold = await SeedMoldAsync(MoldStatus.ReadyToMount);
        var req = new OffMachineRequest { UsageCount = 10, Reason = "测试" };
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.OffMachineAsync(mold.Id, req, AdminUser()));
    }

    // ============ RepairAsync ============

    [Theory]
    [InlineData("Supplier", MoldStatus.FactoryRepair, true)]
    [InlineData("Self",     MoldStatus.SelfRepair,   true)]
    [InlineData("Store",    MoldStatus.InStock,      false)]
    public async Task Repair_FromOffPendingRepair_TransitionsCorrectly(
        string option, int expectedStatus, bool shouldIncreaseCount)
    {
        var mold = await SeedMoldAsync(MoldStatus.OffPendingRepair);
        var req = new RepairRequest { OptionKey = option };
        var dto = await _service.RepairAsync(mold.Id, req, AdminUser());

        Assert.Equal(expectedStatus, dto.CurrentStatus);
        Assert.Equal(shouldIncreaseCount ? 1 : 0, dto.TotalRepairCount);
    }

    [Fact]
    public async Task Repair_EmptyOption_Throws()
    {
        var mold = await SeedMoldAsync(MoldStatus.OffPendingRepair);
        var req = new RepairRequest { OptionKey = "" };
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.RepairAsync(mold.Id, req, AdminUser()));
    }

    [Fact]
    public async Task Repair_UnknownOption_Throws()
    {
        var mold = await SeedMoldAsync(MoldStatus.OffPendingRepair);
        var req = new RepairRequest { OptionKey = "Invalid" };
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.RepairAsync(mold.Id, req, AdminUser()));
    }

    [Fact]
    public async Task Repair_FromInUse_Fails()
    {
        var mold = await SeedMoldAsync(MoldStatus.InUse, machineNo: "M01");
        var req = new RepairRequest { OptionKey = "Self" };
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.RepairAsync(mold.Id, req, AdminUser()));
    }

    // ============ ConfirmRepairAsync ============

    [Fact]
    public async Task ConfirmRepair_FromFactoryRepair_TransitionsToReady()
    {
        var mold = await SeedMoldAsync(MoldStatus.FactoryRepair, lastUsage: 50);
        var req = new ConfirmRepairRequest { ToolIntact = true, MoldShapeGood = true };
        var dto = await _service.ConfirmRepairAsync(mold.Id, req, AdminUser());

        Assert.Equal(MoldStatus.ReadyToMount, dto.CurrentStatus);
        Assert.Equal(0, dto.LastUsageCount);
    }

    [Fact]
    public async Task ConfirmRepair_FromSelfRepair_TransitionsToReady()
    {
        var mold = await SeedMoldAsync(MoldStatus.SelfRepair);
        var req = new ConfirmRepairRequest { ToolIntact = true, MoldShapeGood = true };
        var dto = await _service.ConfirmRepairAsync(mold.Id, req, AdminUser());
        Assert.Equal(MoldStatus.ReadyToMount, dto.CurrentStatus);
    }

    [Fact]
    public async Task ConfirmRepair_FromInStock_TransitionsToReady_WithoutCheckbox()
    {
        // 库存出库不强制复选框
        var mold = await SeedMoldAsync(MoldStatus.InStock);
        var req = new ConfirmRepairRequest { ToolIntact = false, MoldShapeGood = false };
        var dto = await _service.ConfirmRepairAsync(mold.Id, req, AdminUser());
        Assert.Equal(MoldStatus.ReadyToMount, dto.CurrentStatus);
    }

    [Fact]
    public async Task ConfirmRepair_MissingCheckboxes_Throws()
    {
        var mold = await SeedMoldAsync(MoldStatus.FactoryRepair);
        var req = new ConfirmRepairRequest { ToolIntact = false, MoldShapeGood = true };
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.ConfirmRepairAsync(mold.Id, req, AdminUser()));
    }

    // ============ ChangeBladeAsync ============

    [Fact]
    public async Task ChangeBlade_FromOffPendingRepair_ResetsCountsAndKeepsStatus()
    {
        var mold = await SeedMoldAsync(MoldStatus.OffPendingRepair, totalUsage: 500, lastUsage: 100);
        var req = new AdminPasswordRequest { Password = "admin@123" };
        var dto = await _service.ChangeBladeAsync(mold.Id, req, AdminUser());

        Assert.Equal(MoldStatus.OffPendingRepair, dto.CurrentStatus);  // 状态保持不变
        Assert.Equal(0, dto.TotalUsageCount);
        Assert.Equal(0, dto.LastUsageCount);
    }

    [Fact]
    public async Task ChangeBlade_FromReadyToMount_KeepsStatus()
    {
        var mold = await SeedMoldAsync(MoldStatus.ReadyToMount, totalUsage: 500);
        var req = new AdminPasswordRequest { Password = "admin@123" };
        var dto = await _service.ChangeBladeAsync(mold.Id, req, AdminUser());
        Assert.Equal(MoldStatus.ReadyToMount, dto.CurrentStatus);
        Assert.Equal(0, dto.TotalUsageCount);
    }

    [Fact]
    public async Task ChangeBlade_WrongPassword_Throws()
    {
        // 模拟密码校验失败
        _authMock.Setup(x => x.VerifyAdminPasswordAsync(It.IsAny<int>(), It.IsAny<string>()))
            .ThrowsAsync(new BadRequestException("管理员密码校验失败"));

        var mold = await SeedMoldAsync(MoldStatus.OffPendingRepair);
        var req = new AdminPasswordRequest { Password = "wrong" };
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.ChangeBladeAsync(mold.Id, req, AdminUser()));
    }

    [Fact]
    public async Task ChangeBlade_FromInUse_Fails()
    {
        var mold = await SeedMoldAsync(MoldStatus.InUse, machineNo: "M01");
        var req = new AdminPasswordRequest { Password = "admin@123" };
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.ChangeBladeAsync(mold.Id, req, AdminUser()));
    }

    // ============ ScrapAsync ============

    [Fact]
    public async Task Scrap_FromOffPendingRepair_TransitionsToScrapped()
    {
        var mold = await SeedMoldAsync(MoldStatus.OffPendingRepair);
        var req = new AdminPasswordRequest { Password = "admin@123" };
        var dto = await _service.ScrapAsync(mold.Id, req, AdminUser());
        Assert.Equal(MoldStatus.Scrapped, dto.CurrentStatus);
        Assert.Null(dto.CurrentMachineNo);
    }

    [Fact]
    public async Task Scrap_FromReadyToMount_TransitionsToScrapped()
    {
        var mold = await SeedMoldAsync(MoldStatus.ReadyToMount);
        var req = new AdminPasswordRequest { Password = "admin@123" };
        var dto = await _service.ScrapAsync(mold.Id, req, AdminUser());
        Assert.Equal(MoldStatus.Scrapped, dto.CurrentStatus);
    }

    [Fact]
    public async Task Scrap_WrongPassword_Throws()
    {
        _authMock.Setup(x => x.VerifyAdminPasswordAsync(It.IsAny<int>(), It.IsAny<string>()))
            .ThrowsAsync(new BadRequestException("管理员密码校验失败"));
        var mold = await SeedMoldAsync(MoldStatus.OffPendingRepair);
        var req = new AdminPasswordRequest { Password = "wrong" };
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.ScrapAsync(mold.Id, req, AdminUser()));
    }

    [Fact]
    public async Task Scrap_FromInUse_Fails()
    {
        var mold = await SeedMoldAsync(MoldStatus.InUse, machineNo: "M01");
        var req = new AdminPasswordRequest { Password = "admin@123" };
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.ScrapAsync(mold.Id, req, AdminUser()));
    }

    // ============ 查询接口 ============

    [Fact]
    public async Task GetById_ExistingMold_ReturnsDto()
    {
        var mold = await SeedMoldAsync();
        var dto = await _service.GetByIdAsync(mold.Id);
        Assert.NotNull(dto);
        Assert.Equal(mold.ProjectCode, dto!.ProjectCode);
    }

    [Fact]
    public async Task GetById_NonExistentMold_ReturnsNull()
    {
        var dto = await _service.GetByIdAsync(9999);
        Assert.Null(dto);
    }

    [Fact]
    public async Task GetByProjectCode_ExistingMold_ReturnsDto()
    {
        var mold = await SeedMoldAsync();
        var dto = await _service.GetByProjectCodeAsync(mold.ProjectCode);
        Assert.NotNull(dto);
    }

    [Fact]
    public async Task QueryAsync_FilterByStatus_ReturnsMatching()
    {
        await SeedMoldAsync(MoldStatus.InStock);
        await SeedMoldAsync(MoldStatus.InUse, machineNo: "M01");
        var req = new MoldQueryRequest { CurrentStatus = MoldStatus.InUse, PageIndex = 1, PageSize = 10 };
        var result = await _service.QueryAsync(req);
        Assert.Equal(1, result.Total);
        Assert.All(result.Items, d => Assert.Equal(MoldStatus.InUse, d.CurrentStatus));
    }

    [Fact]
    public async Task QueryAsync_FilterByProjectCode_ReturnsMatching()
    {
        var m1 = await SeedMoldAsync();
        var m2 = await SeedMoldAsync();
        m2.ProjectCode = "SPEC-001";
        await _db.SaveChangesAsync();

        var req = new MoldQueryRequest { ProjectCode = "SPEC", PageIndex = 1, PageSize = 10 };
        var result = await _service.QueryAsync(req);
        Assert.Equal(1, result.Total);
        Assert.Equal("SPEC-001", result.Items[0].ProjectCode);
    }

    // ============ 机台在位 ============

    [Fact]
    public async Task ListInUseByMachine_ReturnsOnlyInUseMolds()
    {
        await SeedMoldAsync(MoldStatus.InUse, machineNo: "M01");
        await SeedMoldAsync(MoldStatus.ReadyToMount);
        await SeedMoldAsync(MoldStatus.InStock);

        var list = await _service.ListInUseByMachineAsync(null);
        Assert.Single(list);
        Assert.Equal("M01", list[0].MachineNo);
    }

    [Fact]
    public async Task ListInUseByMachine_FilterByMachineNo()
    {
        await SeedMoldAsync(MoldStatus.InUse, machineNo: "M01");
        await SeedMoldAsync(MoldStatus.InUse, machineNo: "M02");

        var list = await _service.ListInUseByMachineAsync("M02");
        Assert.Single(list);
        Assert.Equal("M02", list[0].MachineNo);
    }

    [Fact]
    public async Task FindMachineByMold_InUse_ReturnsList()
    {
        var mold = await SeedMoldAsync(MoldStatus.InUse, machineNo: "M01");
        var list = await _service.FindMachineByMoldAsync(mold.ProjectCode);
        Assert.Single(list);
        Assert.Equal("M01", list[0].MachineNo);
    }

    [Fact]
    public async Task FindMachineByMold_NotInUse_ReturnsEmpty()
    {
        var mold = await SeedMoldAsync(MoldStatus.ReadyToMount);
        var list = await _service.FindMachineByMoldAsync(mold.ProjectCode);
        Assert.Empty(list);
    }

    // ============ 端到端业务流程 ============

    [Fact]
    public async Task EndToEnd_Lifecycle_BuildToOffMachine()
    {
        // 1. 建档
        var user = AdminUser();
        var saveReq = new MoldSaveRequest
        {
            ProjectCode = "E2E-001",
            MoldName = "端到端模具",
            FactoryDate = DateTime.UtcNow,
        };
        var mold = await _service.SaveAsync(saveReq, user);
        Assert.Equal(MoldStatus.InStock, mold.CurrentStatus);

        // 2. 出库（库存 -> 预备上机）
        var confirmReq = new ConfirmRepairRequest { ToolIntact = false, MoldShapeGood = false };
        mold = await _service.ConfirmRepairAsync(mold.Id, confirmReq, user);
        Assert.Equal(MoldStatus.ReadyToMount, mold.CurrentStatus);

        // 3. 上机
        _dictMock.Setup(x => x.ListByTypeAsync(DictTypes.MachineNo))
            .ReturnsAsync(new List<DictionaryDto> { new() { DictKey = "M01" } });
        var onReq = new OnMachineRequest { MachineNo = "M01", WarningConfirmed = false };
        mold = await _service.OnMachineAsync(mold.Id, onReq, user);
        Assert.Equal(MoldStatus.InUse, mold.CurrentStatus);

        // 4. 下机
        var offReq = new OffMachineRequest { UsageCount = 30, Reason = "正常磨损" };
        mold = await _service.OffMachineAsync(mold.Id, offReq, user);
        Assert.Equal(MoldStatus.OffPendingRepair, mold.CurrentStatus);
        Assert.Equal(30, mold.TotalUsageCount);
        Assert.Equal(30, mold.LastUsageCount);

        // 5. 维修
        var repairReq = new RepairRequest { OptionKey = "Self" };
        mold = await _service.RepairAsync(mold.Id, repairReq, user);
        Assert.Equal(MoldStatus.SelfRepair, mold.CurrentStatus);
        Assert.Equal(1, mold.TotalRepairCount);

        // 6. 维修结果确认
        var confirmRepairReq = new ConfirmRepairRequest { ToolIntact = true, MoldShapeGood = true };
        mold = await _service.ConfirmRepairAsync(mold.Id, confirmRepairReq, user);
        Assert.Equal(MoldStatus.ReadyToMount, mold.CurrentStatus);
        Assert.Equal(0, mold.LastUsageCount);  // 重置
        Assert.Equal(30, mold.TotalUsageCount);  // 保留

        // 7. 再次上机 -> 下机 -> 寿命预警 -> 换刀
        _dictMock.Setup(x => x.ListByTypeAsync(DictTypes.MachineNo))
            .ReturnsAsync(new List<DictionaryDto> { new() { DictKey = "M01" } });
        var onReq2 = new OnMachineRequest { MachineNo = "M01", WarningConfirmed = false };
        mold = await _service.OnMachineAsync(mold.Id, onReq2, user);
        Assert.Equal(MoldStatus.InUse, mold.CurrentStatus);

        var offReq2 = new OffMachineRequest { UsageCount = 90, Reason = "寿命预警" };  // 90 > 80 阈值
        mold = await _service.OffMachineAsync(mold.Id, offReq2, user);
        Assert.Equal(90, mold.LastUsageCount);

        // 8. 换刀（高危，状态保持）
        var changeReq = new AdminPasswordRequest { Password = "admin@123" };
        mold = await _service.ChangeBladeAsync(mold.Id, changeReq, user);
        Assert.Equal(MoldStatus.OffPendingRepair, mold.CurrentStatus);  // 状态保持
        Assert.Equal(0, mold.TotalUsageCount);  // 重置
        Assert.Equal(0, mold.LastUsageCount);

        // 验证操作日志写入
        var logReq = new OperationLogQueryRequest { ProjectCode = "E2E-001", PageIndex = 1, PageSize = 50 };
        var logs = await _logSvc.QueryAsync(logReq);
        Assert.True(logs.Total >= 6);  // 至少 6 条操作记录
    }
}
