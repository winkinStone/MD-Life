/* Idempotent platform SSO identity migration. */
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.SysUser', N'PlatformUserId') IS NULL
    ALTER TABLE dbo.SysUser ADD PlatformUserId BIGINT NULL;

IF COL_LENGTH(N'dbo.SysUser', N'EmployeeNo') IS NULL
    ALTER TABLE dbo.SysUser ADD EmployeeNo NVARCHAR(50) NULL;

IF COL_LENGTH(N'dbo.SysUser', N'DingTalkUserId') IS NULL
    ALTER TABLE dbo.SysUser ADD DingTalkUserId NVARCHAR(100) NULL;

IF COL_LENGTH(N'dbo.SysUser', N'Department') IS NULL
    ALTER TABLE dbo.SysUser ADD Department NVARCHAR(200) NULL;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.SysUser')
      AND name = N'UX_SysUser_PlatformUserId'
)
    EXEC(N'CREATE UNIQUE NONCLUSTERED INDEX UX_SysUser_PlatformUserId
          ON dbo.SysUser (PlatformUserId)
          WHERE PlatformUserId IS NOT NULL;');

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.SysUser')
      AND name = N'IX_SysUser_EmployeeNo'
)
    EXEC(N'CREATE NONCLUSTERED INDEX IX_SysUser_EmployeeNo
          ON dbo.SysUser (EmployeeNo)
          WHERE EmployeeNo IS NOT NULL;');

COMMIT TRANSACTION;
