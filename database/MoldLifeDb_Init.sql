/* ============================================================================
 * 模具切刀全生命周期寿命管控系统 - 数据库初始化脚本
 * Database: SQL Server 2016+
 * Encoding: UTF-8 (脚本以 Unicode 保存)
 * 说明：直接在 SSMS 中执行本脚本即可完成库表初始化与字典数据装载
 * ============================================================================ */

USE master;
GO

IF DB_ID(N'MoldLifeDb') IS NOT NULL
BEGIN
    -- 生产环境请改为 ALTER DATABASE MoldLifeDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE MoldLifeDb;
    PRINT N'数据库 MoldLifeDb 已存在，跳过创建';
END
ELSE
BEGIN
    CREATE DATABASE MoldLifeDb COLLATE Chinese_PRC_CI_AS;
    PRINT N'数据库 MoldLifeDb 已创建';
END
GO

USE MoldLifeDb;
GO

/* ----------------------------------------------------------------------------
 * 通用说明
 *   时间统一使用 datetime2(7)
 *   字符串统一使用 nvarchar，避免中文乱码
 *   数量字段单位：万次
 *   状态枚举（MoldStatus）：
 *     0 库存中   1 预备上机   2 上机使用中   3 下机待维修
 *     4 返厂维修中   5 自主维修中   6 已报废
 *   用户角色（UserRole）：
 *     0 普通用户   1 管理员   2 授权账号（可建档）
 *   SysUser 平台同步字段（任一存在非空值即视为外部平台同步账号，
 *   不可在本系统直接修改/删除/重置密码）：
 *     PlatformUserId   外部平台用户ID（BIGINT，唯一索引，过滤 NULL）
 *     EmployeeNo       工号
 *     DingTalkUserId   钉钉用户ID
 *     Department       部门
 * -------------------------------------------------------------------------- */

/* 1. 字典表 ------------------------------------------------------------------ */
IF OBJECT_ID(N'dbo.Dictionary', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Dictionary
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Dictionary_Id PRIMARY KEY,
        DictType    NVARCHAR(50)  NOT NULL,                              -- 字典分类
        DictKey     NVARCHAR(100) NOT NULL,                              -- 字典键
        DictValue   NVARCHAR(200) NOT NULL,                              -- 字典值
        SortOrder   INT            NOT NULL CONSTRAINT DF_Dictionary_SortOrder DEFAULT (0),
        IsEnabled   BIT            NOT NULL CONSTRAINT DF_Dictionary_IsEnabled DEFAULT (1),
        Remark      NVARCHAR(200) NULL,
        CreatedAt   DATETIME2(7)  NOT NULL CONSTRAINT DF_Dictionary_CreatedAt DEFAULT (SYSUTCDATETIME())
    );

    ALTER TABLE dbo.Dictionary
        ADD CONSTRAINT UQ_Dictionary_Type_Key UNIQUE (DictType, DictKey);

    PRINT N'表 Dictionary 已创建';
END
GO

/* 2. 机台字典（可独立维护，亦放入 Dictionary 的 MachineNo 类型）------------------ */
-- 沿用 Dictionary 表，DictType = 'MachineNo'

/* 3. 系统用户表 ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.SysUser', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SysUser
    (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SysUser_Id PRIMARY KEY,
        Account         NVARCHAR(50)  NOT NULL,
        UserName        NVARCHAR(50)  NOT NULL,
        PasswordHash    NVARCHAR(64)  NOT NULL,                              -- MD5(Salt + Password) 16进制小写
        PasswordSalt    NVARCHAR(32)  NOT NULL,                              -- 随机盐，16位
        Role            INT           NOT NULL CONSTRAINT DF_SysUser_Role DEFAULT (0), -- 0普通 1管理员 2授权账号
        IsEnabled       BIT           NOT NULL CONSTRAINT DF_SysUser_IsEnabled DEFAULT (1),
        Remark          NVARCHAR(200) NULL,
        PlatformUserId  BIGINT        NULL,                                  -- 外部平台用户ID（SSO 同步）
        EmployeeNo      NVARCHAR(50)  NULL,                                  -- 工号（SSO 同步）
        DingTalkUserId  NVARCHAR(100) NULL,                                  -- 钉钉用户ID（SSO 同步）
        Department      NVARCHAR(200) NULL,                                  -- 部门（SSO 同步）
        CreatedAt       DATETIME2(7)  NOT NULL CONSTRAINT DF_SysUser_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt       DATETIME2(7)  NOT NULL CONSTRAINT DF_SysUser_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        LastLoginAt     DATETIME2(7)  NULL
    );

    ALTER TABLE dbo.SysUser
        ADD CONSTRAINT UQ_SysUser_Account UNIQUE (Account);

    CREATE UNIQUE INDEX UX_SysUser_PlatformUserId
        ON dbo.SysUser (PlatformUserId)
        WHERE PlatformUserId IS NOT NULL;

    CREATE INDEX IX_SysUser_EmployeeNo
        ON dbo.SysUser (EmployeeNo)
        WHERE EmployeeNo IS NOT NULL;

    PRINT N'表 SysUser 已创建';
END
GO

/* 3.1 SysUser 表结构增量补充（库已存在但缺少平台同步字段时的兼容升级）----------- */
IF OBJECT_ID(N'dbo.SysUser', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SysUser') AND name = N'PlatformUserId')
        ALTER TABLE dbo.SysUser ADD PlatformUserId BIGINT NULL;
    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SysUser') AND name = N'EmployeeNo')
        ALTER TABLE dbo.SysUser ADD EmployeeNo NVARCHAR(50) NULL;
    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SysUser') AND name = N'DingTalkUserId')
        ALTER TABLE dbo.SysUser ADD DingTalkUserId NVARCHAR(100) NULL;
    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SysUser') AND name = N'Department')
        ALTER TABLE dbo.SysUser ADD Department NVARCHAR(200) NULL;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_SysUser_PlatformUserId' AND object_id = OBJECT_ID(N'dbo.SysUser'))
        CREATE UNIQUE INDEX UX_SysUser_PlatformUserId
            ON dbo.SysUser (PlatformUserId)
            WHERE PlatformUserId IS NOT NULL;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SysUser_EmployeeNo' AND object_id = OBJECT_ID(N'dbo.SysUser'))
        CREATE INDEX IX_SysUser_EmployeeNo
            ON dbo.SysUser (EmployeeNo)
            WHERE EmployeeNo IS NOT NULL;
END
GO

/* 4. 模具主表 --------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Mold', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Mold
    (
        Id                    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Mold_Id PRIMARY KEY,
        ProjectCode           NVARCHAR(50)  NOT NULL,                          -- 工程编号（唯一码）
        MoldName              NVARCHAR(100) NOT NULL,                          -- 模具名称
        FactoryDate           DATE           NOT NULL,                          -- 出厂日期
        ManufacturerId        INT            NULL,                             -- 制造公司（FK->Dictionary）
        PolarityId            INT            NULL,                             -- 正负极（FK->Dictionary）
        CategoryId            INT            NULL,                             -- 模具分类（FK->Dictionary）
        CurrentStatus         INT            NOT NULL CONSTRAINT DF_Mold_CurrentStatus DEFAULT (0), -- 默认库存中
        TotalUsageCount       INT            NOT NULL CONSTRAINT DF_Mold_TotalUsageCount DEFAULT (0),  -- 总使用次数（万次）
        LastUsageCount        INT            NOT NULL CONSTRAINT DF_Mold_LastUsageCount DEFAULT (0),   -- 前次使用次数（万次）
        CurrentMachineNo      NVARCHAR(50)  NULL,                             -- 当前机台号
        TotalOnMachineCount   INT            NOT NULL CONSTRAINT DF_Mold_TotalOnMachineCount DEFAULT (0),  -- 累计上机次数
        TotalOffMachineCount  INT            NOT NULL CONSTRAINT DF_Mold_TotalOffMachineCount DEFAULT (0), -- 累计下机次数
        TotalRepairCount      INT            NOT NULL CONSTRAINT DF_Mold_TotalRepairCount DEFAULT (0),     -- 累计返修次数
        Remark                NVARCHAR(500) NULL,
        IsDeleted             BIT            NOT NULL CONSTRAINT DF_Mold_IsDeleted DEFAULT (0),
        CreatedAt             DATETIME2(7)  NOT NULL CONSTRAINT DF_Mold_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt             DATETIME2(7)  NOT NULL CONSTRAINT DF_Mold_UpdatedAt DEFAULT (SYSUTCDATETIME())
    );

    ALTER TABLE dbo.Mold
        ADD CONSTRAINT UQ_Mold_ProjectCode UNIQUE (ProjectCode);

    CREATE INDEX IX_Mold_Status         ON dbo.Mold (CurrentStatus) WHERE IsDeleted = 0;
    CREATE INDEX IX_Mold_MachineNo       ON dbo.Mold (CurrentMachineNo) WHERE IsDeleted = 0 AND CurrentMachineNo IS NOT NULL;
    CREATE INDEX IX_Mold_Manufacturer    ON dbo.Mold (ManufacturerId) WHERE IsDeleted = 0;
    CREATE INDEX IX_Mold_FactoryDate     ON dbo.Mold (FactoryDate) WHERE IsDeleted = 0;

    PRINT N'表 Mold 已创建';
END
GO

/* 5. 操作日志表 ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.OperationLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OperationLog
    (
        Id               BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OperationLog_Id PRIMARY KEY,
        MoldId            INT           NULL,                                -- 关联模具（建档、用户操作可能为空）
        ProjectCode       NVARCHAR(50)  NULL,                                -- 冗余存便于无 Mold 也能查询
        OperationType     NVARCHAR(50)  NOT NULL,                            -- CreateMold/OnMachine/OffMachine/Repair/ChangeBlade/Scrap/Confirm/UpdateMold...
        StatusFrom        INT           NULL,
        StatusTo          INT           NULL,
        UsageCount        INT           NULL,                                -- 本次使用次数（万次）
        MachineNo         NVARCHAR(50)  NULL,
        OperatorId        INT           NULL,
        OperatorAccount   NVARCHAR(50)  NULL,
        OperatorName      NVARCHAR(50)  NULL,
        IPAddress         NVARCHAR(50)  NULL,
        Remark            NVARCHAR(500) NULL,
        OperatedAt        DATETIME2(7)  NOT NULL CONSTRAINT DF_OperationLog_OperatedAt DEFAULT (SYSUTCDATETIME())
    );

    CREATE INDEX IX_OpLog_MoldId      ON dbo.OperationLog (MoldId);
    CREATE INDEX IX_OpLog_ProjectCode  ON dbo.OperationLog (ProjectCode);
    CREATE INDEX IX_OpLog_Type         ON dbo.OperationLog (OperationType);
    CREATE INDEX IX_OpLog_OperatedAt  ON dbo.OperationLog (OperatedAt);

    PRINT N'表 OperationLog 已创建';
END
GO

/* 6. 登录与审计日志表 ------------------------------------------------------- */
IF OBJECT_ID(N'dbo.LoginLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LoginLog
    (
        Id            BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoginLog_Id PRIMARY KEY,
        Account       NVARCHAR(50)  NOT NULL,
        LoginType     NVARCHAR(20)  NOT NULL,                                -- Login/Logout/Query/Update
        IsSuccess     BIT           NOT NULL,
        IPAddress     NVARCHAR(50)  NULL,
        Remark        NVARCHAR(500) NULL,
        OperatedAt    DATETIME2(7)  NOT NULL CONSTRAINT DF_LoginLog_OperatedAt DEFAULT (SYSUTCDATETIME())
    );

    CREATE INDEX IX_LoginLog_Account     ON dbo.LoginLog (Account);
    CREATE INDEX IX_LoginLog_OperatedAt  ON dbo.LoginLog (OperatedAt);

    PRINT N'表 LoginLog 已创建';
END
GO

/* 7. 系统配置表 ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.SystemConfig', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SystemConfig
    (
        Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SystemConfig_Id PRIMARY KEY,
        ConfigKey     NVARCHAR(100) NOT NULL,
        ConfigValue   NVARCHAR(500) NULL,
        Remark        NVARCHAR(200) NULL,
        UpdatedAt     DATETIME2(7)  NOT NULL CONSTRAINT DF_SystemConfig_UpdatedAt DEFAULT (SYSUTCDATETIME())
    );

    ALTER TABLE dbo.SystemConfig
        ADD CONSTRAINT UQ_SystemConfig_Key UNIQUE (ConfigKey);

    PRINT N'表 SystemConfig 已创建';
END
GO

/* ============================================================================
 * 初始化字典数据
 * ============================================================================ */
IF NOT EXISTS (SELECT 1 FROM dbo.Dictionary WHERE DictType = N'Polarity')
BEGIN
    INSERT INTO dbo.Dictionary (DictType, DictKey, DictValue, SortOrder, Remark)
    VALUES
        (N'Polarity', N'Positive', N'正极', 1, N'正极'),
        (N'Polarity', N'Negative', N'负极', 2, N'负极');
    PRINT N'字典 Polarity 初始化完成';
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Dictionary WHERE DictType = N'Manufacturer')
BEGIN
    INSERT INTO dbo.Dictionary (DictType, DictKey, DictValue, SortOrder, Remark)
    VALUES
        (N'Manufacturer', N'MFG-A', N'示例制造公司A', 1, N'默认示例'),
        (N'Manufacturer', N'MFG-B', N'示例制造公司B', 2, N'默认示例'),
        (N'Manufacturer', N'MFG-C', N'示例制造公司C', 3, N'默认示例');
    PRINT N'字典 Manufacturer 初始化完成（示例数据，可后续维护）';
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Dictionary WHERE DictType = N'Category')
BEGIN
    INSERT INTO dbo.Dictionary (DictType, DictKey, DictValue, SortOrder, Remark)
    VALUES
        (N'Category', N'Blade', N'切刀', 1, N'切刀类模具'),
        (N'Category', N'Mold',  N'模具', 2, N'成型模具');
    PRINT N'字典 Category 初始化完成';
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Dictionary WHERE DictType = N'MachineNo')
BEGIN
    INSERT INTO dbo.Dictionary (DictType, DictKey, DictValue, SortOrder, Remark)
    VALUES
        (N'MachineNo', N'M01', N'M01', 1, N'示例机台号'),
        (N'MachineNo', N'M02', N'M02', 2, N'示例机台号'),
        (N'MachineNo', N'M03', N'M03', 3, N'示例机台号'),
        (N'MachineNo', N'M04', N'M04', 4, N'示例机台号');
    PRINT N'字典 MachineNo 初始化完成（示例数据，可后续维护）';
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Dictionary WHERE DictType = N'OffReason')
BEGIN
    INSERT INTO dbo.Dictionary (DictType, DictKey, DictValue, SortOrder, Remark)
    VALUES
        (N'OffReason', N'Wear',      N'正常磨损下机',     1, N''),
        (N'OffReason', N'Damage',    N'异常损坏下机',     2, N''),
        (N'OffReason', N'Maintain',  N'计划保养下机',     3, N''),
        (N'OffReason', N'Other',     N'其他原因',         99, N'');
    PRINT N'字典 OffReason 初始化完成';
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Dictionary WHERE DictType = N'RepairNote')
BEGIN
    INSERT INTO dbo.Dictionary (DictType, DictKey, DictValue, SortOrder, Remark)
    VALUES
        (N'RepairNote', N'Supplier',  N'寄发供应商维修', 1, N''),
        (N'RepairNote', N'Self',      N'自主维修',       2, N''),
        (N'RepairNote', N'Store',     N'存入仓库',       3, N'');
    PRINT N'字典 RepairNote 初始化完成';
END
GO

/* ============================================================================
 * 系统配置初始化
 * ============================================================================ */
IF NOT EXISTS (SELECT 1 FROM dbo.SystemConfig)
BEGIN
    INSERT INTO dbo.SystemConfig (ConfigKey, ConfigValue, Remark)
    VALUES
        (N'QrCodeUrlPrefix',   N'https://your-domain.com/mold/life?code=', N'二维码内容 URL 前缀'),
        (N'QrCodePixelSize',   N'512',                                     N'二维码图片像素尺寸（边长）'),
        (N'QrCodeEccLevel',    N'H',                                       N'二维码容错级别 L/M/Q/H'),
        (N'QrCodeSavePath',    N'C:\MoldLifeQrCode',                       N'二维码图片默认保存路径'),
        (N'TotalUsageLimit',   N'1200',                                    N'模具总累计使用次数上限（万次）'),
        (N'SingleUsageLimit',  N'100',                                     N'单轮上机最大使用次数（万次）'),
        (N'WarningThreshold',  N'80',                                      N'前次使用次数预警阈值（万次）'),
        (N'AdminPasswordHash', N'',                                        N'保留字段，本系统改用按账号密码，不再使用'),
        (N'JwtSecret',         N'REPLACE_WITH_A_RANDOM_SECRET_AT_LEAST_32_CHARS', N'JWT 签名密钥（生产环境请替换）'),
        (N'JwtIssuer',         N'MoldLifeSys',                             N'JWT 颁发者'),
        (N'JwtAudience',       N'MoldLifeSys.User',                        N'JWT 接收方'),
        (N'JwtExpireMinutes',  N'720',                                     N'JWT 过期时间（分钟），默认 12 小时');
    PRINT N'系统配置初始化完成';
END
GO

/* ============================================================================
 * 默认管理员账号
 *   账号：admin    密码：admin@123
 *   盐值：1a2b3c4d5e6f7a8b
 *   哈希算法：MD5(UTF8(Salt + Password))  -> 16 进制小写 32 字符
 *   说明：用 VARCHAR 计算 MD5 与 C# 端 UTF-8 编码结果一致（盐与密码均为 ASCII）
 *   生产环境请立即登录后修改默认密码
 * ============================================================================ */
IF NOT EXISTS (SELECT 1 FROM dbo.SysUser WHERE Account = N'admin')
BEGIN
    DECLARE @salt VARCHAR(32)  = '1a2b3c4d5e6f7a8b';
    DECLARE @pwd  VARCHAR(50)  = 'admin@123';
    DECLARE @hashHex NVARCHAR(64) =
        LOWER(CONVERT(VARCHAR(64), HASHBYTES('MD5', @salt + @pwd), 2));

    INSERT INTO dbo.SysUser (Account, UserName, PasswordHash, PasswordSalt, Role, IsEnabled, Remark)
    VALUES (N'admin', N'系统管理员', @hashHex, @salt, 1, 1, N'默认管理员，首次登录请立即修改密码');

    PRINT N'默认管理员账号已创建：admin / admin@123（哈希由 SQL HASHBYTES 实时计算）';
END
GO

/* ============================================================================
 * 兼容性补充：SQL Server 2016 默认对 datetime2 与 SYSUTCDATETIME 完整支持
 * ============================================================================ */
PRINT N'==== 数据库初始化全部完成 ====';
GO
