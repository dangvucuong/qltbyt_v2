-- Apply after patch_roles_permissions.sql. Use sqlcmd -b -f 65001.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @LockResult int;
    EXEC @LockResult = sys.sp_getapplock
        @Resource = N'QLTBYT.SeedRolesPermissions', @LockMode = N'Exclusive', @LockTimeout = 15000;
    IF @LockResult < 0
        RAISERROR(N'Could not lock role seed.', 16, 1);

    -- U: all users, R: reports, T: technical, W: warehouse, A: system admin.
    DECLARE @Catalog TABLE (Code nvarchar(100) PRIMARY KEY, [Group] nvarchar(100), Cohort char(1));
    INSERT @Catalog VALUES
        (N'dashboard.read', N'Tổng quan', 'U'),
        (N'devices.read', N'Thiết bị', 'U'),
        (N'devices.create', N'Thiết bị', 'T'),
        (N'devices.update', N'Thiết bị', 'U'),
        (N'devices.delete', N'Thiết bị', 'A'),
        (N'devices.import', N'Thiết bị', 'T'),
        (N'devices.export', N'Thiết bị', 'R'),
        (N'devices.transfer', N'Thiết bị', 'T'),
        (N'devices.print', N'Thiết bị', 'R'),
        (N'device_files.manage', N'Tệp và hồ sơ thiết bị', 'T'),
        (N'device_documents.update', N'Tệp và hồ sơ thiết bị', 'T'),
        (N'device_supplies.manage', N'Vật tư đi kèm', 'T'),
        (N'device_supplies.import', N'Vật tư đi kèm', 'T'),
        (N'device_events.read', N'Sự kiện', 'U'),
        (N'device_events.create', N'Sự kiện', 'U'),
        (N'device_events.update', N'Sự kiện', 'T'),
        (N'device_events.attach', N'Sự kiện', 'U'),
        (N'event_keywords.read', N'Sự kiện', 'T'),
        (N'event_keywords.create', N'Sự kiện', 'T'),
        (N'usage_logs.read', N'Nhật ký sử dụng', 'U'),
        (N'usage_logs.create', N'Nhật ký sử dụng', 'T'),
        (N'legacy_usage.capture', N'Nhật ký sử dụng', 'U'),
        (N'legacy_usage.create', N'Nhật ký sử dụng', 'U'),
        (N'inventory.read', N'Kiểm kê', 'U'),
        (N'inventory.export', N'Kiểm kê', 'U'),
        (N'inventory.read_financial', N'Kiểm kê', 'T'),
        (N'reports.read', N'Báo cáo', 'R'),
        (N'reports.export', N'Báo cáo', 'R'),
        (N'warehouse.read', N'Kho TVT', 'W'),
        (N'warehouse.manage', N'Kho TVT', 'W'),
        (N'warehouse.import_stock', N'Kho TVT', 'W'),
        (N'warehouse.export_stock', N'Kho TVT', 'W'),
        (N'warehouse.import_catalog', N'Kho TVT', 'W'),
        (N'warehouse.report_read', N'Kho TVT', 'W'),
        (N'warehouse.report_export', N'Kho TVT', 'R'),
        (N'bidding.read', N'Gói thầu', 'T'),
        (N'bidding.manage', N'Gói thầu', 'A'),
        (N'organizations.read', N'Khoa/phòng', 'U'),
        (N'organizations.create', N'Khoa/phòng', 'A'),
        (N'organizations.import', N'Khoa/phòng', 'A'),
        (N'organizations.update', N'Khoa/phòng', 'A'),
        (N'organizations.delete', N'Khoa/phòng', 'A'),
        (N'personnel.read', N'Nhân sự', 'T'),
        (N'personnel.create', N'Nhân sự', 'T'),
        (N'personnel.update', N'Nhân sự', 'T'),
        (N'personnel.delete', N'Nhân sự', 'T'),
        (N'legal_documents.read', N'Hồ sơ pháp lý', 'T'),
        (N'legal_documents.create', N'Hồ sơ pháp lý', 'T'),
        (N'legal_documents.update', N'Hồ sơ pháp lý', 'T'),
        (N'legal_documents.attach', N'Hồ sơ pháp lý', 'T'),
        (N'legal_documents.delete', N'Hồ sơ pháp lý', 'A'),
        (N'digital_signing.preview', N'Ký số', 'T'),
        (N'digital_signing.use', N'Ký số', 'T'),
        (N'master_data.read', N'Danh mục', 'U'),
        (N'master_data.create', N'Danh mục', 'A'),
        (N'master_data.update', N'Danh mục', 'A'),
        (N'master_data.delete', N'Danh mục', 'A'),
        (N'users.read', N'Tài khoản và vai trò', 'A'),
        (N'users.create', N'Tài khoản và vai trò', 'A'),
        (N'users.update', N'Tài khoản và vai trò', 'A'),
        (N'users.delete', N'Tài khoản và vai trò', 'A'),
        (N'roles.read', N'Tài khoản và vai trò', 'A'),
        (N'roles.manage', N'Tài khoản và vai trò', 'A'),
        (N'users.assign_role', N'Tài khoản và vai trò', 'A'),
        (N'notifications.read', N'Thông báo và audit', 'U'),
        (N'notifications.mark_read', N'Thông báo và audit', 'U'),
        (N'audit_logs.read', N'Thông báo và audit', 'A');

    INSERT dbo.Permissions (Code, Name, [Group])
    SELECT c.Code, c.Code, c.[Group] FROM @Catalog c
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Permissions p WHERE p.Code = c.Code);

    DECLARE @Defaults TABLE (Code nvarchar(100) PRIMARY KEY, Name nvarchar(200));
    INSERT @Defaults VALUES
        (N'SYSTEM_ADMIN', N'Quản trị hệ thống'),
        (N'EQUIPMENT_TECHNICIAN', N'Tổ kho, thiết bị'),
        (N'REGIONAL_ENGINEER', N'Kỹ sư khu vực'),
        (N'NETWORK_STAFF', N'Nhân viên mạng lưới');

    IF EXISTS (SELECT 1 FROM dbo.Roles r JOIN @Defaults d ON d.Code = r.Code WHERE r.IsSystem = 0)
        RAISERROR(N'A custom role already uses a reserved default role code.', 16, 1);

    DECLARE @NewRoles TABLE (Id int PRIMARY KEY, Code nvarchar(100));
    INSERT dbo.Roles (Code, Name, IsSystem)
    OUTPUT inserted.Id, inserted.Code INTO @NewRoles
    SELECT d.Code, d.Name, 1 FROM @Defaults d
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.Code = d.Code);

    -- Initialize new roles only. Keep permission edits on existing roles.
    INSERT dbo.RolePermissions (RoleId, PermissionId)
    SELECT r.Id, p.Id FROM @NewRoles r
    CROSS JOIN @Catalog c
    JOIN dbo.Permissions p ON p.Code = c.Code
    WHERE r.Code = N'SYSTEM_ADMIN' OR c.Cohort = 'U'
       OR (r.Code = N'EQUIPMENT_TECHNICIAN' AND c.Cohort IN ('R', 'T'))
       OR (r.Code = N'REGIONAL_ENGINEER' AND c.Cohort = 'R')
       OR (r.Code = N'NETWORK_STAFF' AND c.Cohort = 'W');

    UPDATE a SET RoleId = r.Id
    FROM dbo.Taikhoan a
    JOIN dbo.Roles r ON r.Code = CASE
        WHEN a.Admin = 1 OR a.LoaiTK = 0 THEN N'SYSTEM_ADMIN'
        WHEN a.LoaiTK = 1 THEN N'EQUIPMENT_TECHNICIAN'
        WHEN a.LoaiTK = 2 THEN N'REGIONAL_ENGINEER'
        WHEN a.LoaiTK = 3 THEN N'NETWORK_STAFF'
    END
    WHERE a.RoleId IS NULL AND r.IsActive = 1 AND r.IsSystem = 1;

    COMMIT TRANSACTION;

    SELECT ID AS AccountId, Admin, LoaiTK FROM dbo.Taikhoan
    WHERE RoleId IS NULL ORDER BY ID;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    DECLARE @ErrorMessage nvarchar(2048) = ERROR_MESSAGE();
    RAISERROR(N'%s', 16, 1, @ErrorMessage);
END CATCH;
