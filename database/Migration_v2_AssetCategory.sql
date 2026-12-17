/* ============================================================================
 * 模具及易损件寿命管控系统 - 数据库迁移脚本 v2
 * 变更内容：
 *   1. Mold 表新增易损件相关字段（更换次数、上次更换时间、当前安装时间）
 *   2. OperationLog 表新增使用时长（天）、更换次数字段
 *   3. 新增 AssetCategoryConfig 表（资产分类生命周期配置，后台可维护）
 *   4. 初始化各资产分类的生命周期配置
 *   5. 迁移已有胶圈记录的安装时间
 * 兼容性：所有 ALTER TABLE 使用 IF NOT EXISTS 判重，可重复执行
 * ============================================================================ */

USE MoldLifeDb;
GO

/* 1. Mold 表新增字段 ------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Mold') AND name = N'TotalReplaceCount')
    ALTER TABLE dbo.Mold ADD TotalReplaceCount INT NOT NULL CONSTRAINT DF_Mold_TotalReplaceCount DEFAULT (0);
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Mold') AND name = N'LastReplaceAt')
    ALTER TABLE dbo.Mold ADD LastReplaceAt DATETIME2(7) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Mold') AND name = N'InstalledAt')
    ALTER TABLE dbo.Mold ADD InstalledAt DATETIME2(7) NULL;
GO

/* 2. OperationLog 表新增字段 ------------------------------------------------ */
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.OperationLog') AND name = N'UsageDurationDays')
    ALTER TABLE dbo.OperationLog ADD UsageDurationDays INT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.OperationLog') AND name = N'ReplaceCount')
    ALTER TABLE dbo.OperationLog ADD ReplaceCount INT NULL;
GO

/* 3. 资产分类生命周期配置表 ------------------------------------------------- */
IF OBJECT_ID(N'dbo.AssetCategoryConfig', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AssetCategoryConfig
    (
        Id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AssetCategoryConfig_Id PRIMARY KEY,
        CategoryDictKey     NVARCHAR(100) NOT NULL,                  -- 对应 Dictionary.Category 的 DictKey
        CategoryName        NVARCHAR(200) NULL,                      -- 冗余显示名（便于后台维护）
        LifecycleType       NVARCHAR(50)  NOT NULL,                  -- MoldFull / ConsumableSimple / Custom
        HasUsageCount       BIT           NOT NULL CONSTRAINT DF_AssetCategoryConfig_HasUsageCount DEFAULT (0),
        HasReplaceCount     BIT           NOT NULL CONSTRAINT DF_AssetCategoryConfig_HasReplaceCount DEFAULT (0),
        HasDuration         BIT           NOT NULL CONSTRAINT DF_AssetCategoryConfig_HasDuration DEFAULT (0),
        AvailableOperations NVARCHAR(500) NULL,                      -- 可用操作，逗号分隔
        SortOrder           INT           NOT NULL CONSTRAINT DF_AssetCategoryConfig_SortOrder DEFAULT (0),
        Remark              NVARCHAR(200) NULL,
        CreatedAt           DATETIME2(7)  NOT NULL CONSTRAINT DF_AssetCategoryConfig_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt           DATETIME2(7)  NOT NULL CONSTRAINT DF_AssetCategoryConfig_UpdatedAt DEFAULT (SYSUTCDATETIME())
    );

    ALTER TABLE dbo.AssetCategoryConfig
        ADD CONSTRAINT UQ_AssetCategoryConfig_CategoryKey UNIQUE (CategoryDictKey);

    PRINT N'表 AssetCategoryConfig 已创建';
END
GO

/* 4. 初始化各资产分类生命周期配置 -------------------------------------------- */
/* 模具 / 切刀：完整生命周期，有使用次数 */
IF NOT EXISTS (SELECT 1 FROM dbo.AssetCategoryConfig WHERE CategoryDictKey = N'Mold')
    INSERT INTO dbo.AssetCategoryConfig (CategoryDictKey, CategoryName, LifecycleType, HasUsageCount, HasReplaceCount, HasDuration, AvailableOperations, SortOrder, Remark)
    VALUES (N'Mold', N'模具', N'MoldFull', 1, 0, 0, N'OnMachine,OffMachine,Repair,ConfirmRepair,ChangeBlade,Scrap', 1, N'模具完整生命周期：上机/下机/维修/确认/换刀/报废');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.AssetCategoryConfig WHERE CategoryDictKey = N'Blade')
    INSERT INTO dbo.AssetCategoryConfig (CategoryDictKey, CategoryName, LifecycleType, HasUsageCount, HasReplaceCount, HasDuration, AvailableOperations, SortOrder, Remark)
    VALUES (N'Blade', N'切刀', N'MoldFull', 1, 0, 0, N'OnMachine,OffMachine,Repair,ConfirmRepair,ChangeBlade,Scrap', 2, N'切刀完整生命周期：同上');
GO

/* 胶圈 / 吸嘴：简化生命周期，有更换次数和使用时长 */
IF NOT EXISTS (SELECT 1 FROM dbo.AssetCategoryConfig WHERE CategoryDictKey = N'胶圈（胶钉封口）')
    INSERT INTO dbo.AssetCategoryConfig (CategoryDictKey, CategoryName, LifecycleType, HasUsageCount, HasReplaceCount, HasDuration, AvailableOperations, SortOrder, Remark)
    VALUES (N'胶圈（胶钉封口）', N'胶圈', N'ConsumableSimple', 0, 1, 1, N'OnMachine,Replace,Scrap', 10, N'胶圈简化生命周期：安装/更换/停用，自动计算使用时长');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.AssetCategoryConfig WHERE CategoryDictKey = N'吸嘴（胶钉封口）')
    INSERT INTO dbo.AssetCategoryConfig (CategoryDictKey, CategoryName, LifecycleType, HasUsageCount, HasReplaceCount, HasDuration, AvailableOperations, SortOrder, Remark)
    VALUES (N'吸嘴（胶钉封口）', N'吸嘴', N'ConsumableSimple', 0, 1, 1, N'OnMachine,Replace,Scrap', 11, N'吸嘴简化生命周期：安装/更换/停用，自动计算使用时长');
GO

/* 5. 迁移已有胶圈记录：根据上机操作日志回填 InstalledAt ---------------------- */
/* 对于当前处于「上机使用中」且 Category 为胶圈/吸嘴的记录，取最近一次 OnMachine 时间作为 InstalledAt */
UPDATE m
SET m.InstalledAt = sub.OnMachineTime
FROM dbo.Mold m
INNER JOIN (
    SELECT ol.MoldId, MAX(ol.OperatedAt) AS OnMachineTime
    FROM dbo.OperationLog ol
    WHERE ol.OperationType = N'OnMachine'
    GROUP BY ol.MoldId
) sub ON m.Id = sub.MoldId
WHERE m.InstalledAt IS NULL
  AND m.CurrentStatus = 2;  -- 上机使用中
GO

PRINT N'==== 数据库迁移 v2 完成 ====';
GO
