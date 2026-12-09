-- Apply to the target database before starting API builds that map Taikhoan.RoleId.
-- Role seeding and legacy-account backfill are separate deployment steps.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Taikhoan', N'U') IS NULL
        RAISERROR(N'Taikhoan table is required.', 16, 1);

    IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
        CREATE TABLE dbo.Roles (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
            Code nvarchar(100) NOT NULL CONSTRAINT UQ_Roles_Code UNIQUE,
            Name nvarchar(200) NOT NULL,
            Description nvarchar(500) NULL,
            IsActive bit NOT NULL CONSTRAINT DF_Roles_IsActive DEFAULT (1),
            IsSystem bit NOT NULL CONSTRAINT DF_Roles_IsSystem DEFAULT (0)
        );

    IF OBJECT_ID(N'dbo.Permissions', N'U') IS NULL
        CREATE TABLE dbo.Permissions (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Permissions PRIMARY KEY,
            Code nvarchar(100) NOT NULL CONSTRAINT UQ_Permissions_Code UNIQUE,
            Name nvarchar(200) NOT NULL,
            [Group] nvarchar(100) NOT NULL,
            Description nvarchar(500) NULL
        );

    IF OBJECT_ID(N'dbo.RolePermissions', N'U') IS NULL
        CREATE TABLE dbo.RolePermissions (
            RoleId int NOT NULL,
            PermissionId int NOT NULL,
            CONSTRAINT PK_RolePermissions PRIMARY KEY (RoleId, PermissionId),
            CONSTRAINT FK_RolePermissions_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id),
            CONSTRAINT FK_RolePermissions_Permissions FOREIGN KEY (PermissionId) REFERENCES dbo.Permissions(Id)
        );

    IF COL_LENGTH(N'dbo.Taikhoan', N'RoleId') IS NULL
        ALTER TABLE dbo.Taikhoan ADD RoleId int NULL;

    IF OBJECT_ID(N'dbo.FK_Taikhoan_Roles_RoleId', N'F') IS NULL
        EXEC(N'ALTER TABLE dbo.Taikhoan WITH CHECK ADD CONSTRAINT FK_Taikhoan_Roles_RoleId
            FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id);');

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Taikhoan') AND name = N'IX_Taikhoan_RoleId')
        EXEC(N'CREATE INDEX IX_Taikhoan_RoleId ON dbo.Taikhoan(RoleId);');

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.RolePermissions') AND name = N'IX_RolePermissions_PermissionId')
        CREATE INDEX IX_RolePermissions_PermissionId ON dbo.RolePermissions(PermissionId);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    DECLARE @ErrorMessage nvarchar(2048) = ERROR_MESSAGE();
    RAISERROR(N'%s', 16, 1, @ErrorMessage);
END CATCH;
