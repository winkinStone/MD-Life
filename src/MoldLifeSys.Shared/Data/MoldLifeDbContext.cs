using Microsoft.EntityFrameworkCore;
using MoldLifeSys.Shared.Entities;

namespace MoldLifeSys.Shared.Data;

/// <summary>
/// 模具切刀全生命周期管控系统 DbContext（EF Core 8 + SQL Server）。
/// 由 Web 端与桌面端共用，禁止前端直连数据库（Web 前端通过 API 调用）。
/// </summary>
public class MoldLifeDbContext : DbContext
{
    public MoldLifeDbContext(DbContextOptions<MoldLifeDbContext> options) : base(options) { }

    /// <summary>桌面端 WinForms 直连数据库场景使用：通过连接字符串构造（自动启用 SQL Server）。</summary>
    public MoldLifeDbContext(string connectionString) : this(BuildOptions(connectionString)) { }

    private static DbContextOptions<MoldLifeDbContext> BuildOptions(string connectionString)
    {
        var optionsBuilder = new DbContextOptionsBuilder<MoldLifeDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql => sql.CommandTimeout(60));
        return optionsBuilder.Options;
    }

    public DbSet<Mold> Molds => Set<Mold>();
    public DbSet<Dictionary> Dictionaries => Set<Dictionary>();
    public DbSet<SysUser> SysUsers => Set<SysUser>();
    public DbSet<OperationLog> OperationLogs => Set<OperationLog>();
    public DbSet<LoginLog> LoginLogs => Set<LoginLog>();
    public DbSet<SystemConfig> SystemConfigs => Set<SystemConfig>();
    public DbSet<AssetCategoryConfig> AssetCategoryConfigs => Set<AssetCategoryConfig>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // ============== Mold ==============
        b.Entity<Mold>(e =>
        {
            e.HasIndex(x => x.ProjectCode).IsUnique();
            e.HasIndex(x => x.CurrentStatus);
            e.HasIndex(x => x.CurrentMachineNo);
            e.HasIndex(x => x.ManufacturerId);
            e.HasIndex(x => x.FactoryDate);
            e.Property(x => x.IsDeleted).HasDefaultValue(false);
            e.Property(x => x.CurrentStatus).HasDefaultValue(0);
            e.Property(x => x.TotalUsageCount).HasDefaultValue(0);
            e.Property(x => x.LastUsageCount).HasDefaultValue(0);
            e.Property(x => x.TotalOnMachineCount).HasDefaultValue(0);
            e.Property(x => x.TotalOffMachineCount).HasDefaultValue(0);
            e.Property(x => x.TotalRepairCount).HasDefaultValue(0);
            e.Property(x => x.TotalReplaceCount).HasDefaultValue(0);
        });

        // ============== Dictionary ==============
        b.Entity<Dictionary>(e =>
        {
            e.HasIndex(x => new { x.DictType, x.DictKey }).IsUnique();
            e.HasIndex(x => x.DictType);
            e.Property(x => x.SortOrder).HasDefaultValue(0);
            e.Property(x => x.IsEnabled).HasDefaultValue(true);
        });

        // ============== SysUser ==============
        b.Entity<SysUser>(e =>
        {
            e.HasIndex(x => x.Account).IsUnique();
            e.HasIndex(x => x.PlatformUserId).IsUnique().HasFilter("[PlatformUserId] IS NOT NULL");
            e.HasIndex(x => x.EmployeeNo);
            e.Property(x => x.Role).HasDefaultValue(0);
            e.Property(x => x.IsEnabled).HasDefaultValue(true);
        });

        // ============== OperationLog ==============
        b.Entity<OperationLog>(e =>
        {
            e.HasIndex(x => x.MoldId);
            e.HasIndex(x => x.ProjectCode);
            e.HasIndex(x => x.OperationType);
            e.HasIndex(x => x.OperatedAt);
        });

        // ============== LoginLog ==============
        b.Entity<LoginLog>(e =>
        {
            e.HasIndex(x => x.Account);
            e.HasIndex(x => x.OperatedAt);
        });

        // ============== SystemConfig ==============
        b.Entity<SystemConfig>(e =>
        {
            e.HasIndex(x => x.ConfigKey).IsUnique();
        });

        // ============== AssetCategoryConfig ==============
        b.Entity<AssetCategoryConfig>(e =>
        {
            e.HasIndex(x => x.CategoryDictKey).IsUnique();
            e.Property(x => x.HasUsageCount).HasDefaultValue(false);
            e.Property(x => x.HasReplaceCount).HasDefaultValue(false);
            e.Property(x => x.HasDuration).HasDefaultValue(false);
            e.Property(x => x.SortOrder).HasDefaultValue(0);
        });
    }
}
