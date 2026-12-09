namespace QLTBYT.API.Authorization;

public static class PermissionCodes
{
    internal static bool IsSystemAdminOnly(string code) =>
        code is RolesRead or RolesManage or UsersAssignRole;

    public const string DashboardRead = "dashboard.read";
    public const string DevicesRead = "devices.read";
    public const string DevicesCreate = "devices.create";
    public const string DevicesUpdate = "devices.update";
    public const string DevicesDelete = "devices.delete";
    public const string DevicesImport = "devices.import";
    public const string DevicesExport = "devices.export";
    public const string DevicesTransfer = "devices.transfer";
    public const string DevicesPrint = "devices.print";
    public const string DeviceFilesManage = "device_files.manage";
    public const string DeviceDocumentsUpdate = "device_documents.update";
    public const string DeviceSuppliesManage = "device_supplies.manage";
    public const string DeviceSuppliesImport = "device_supplies.import";
    public const string DeviceEventsRead = "device_events.read";
    public const string DeviceEventsCreate = "device_events.create";
    public const string DeviceEventsUpdate = "device_events.update";
    public const string DeviceEventsAttach = "device_events.attach";
    public const string EventKeywordsRead = "event_keywords.read";
    public const string EventKeywordsCreate = "event_keywords.create";
    public const string UsageLogsRead = "usage_logs.read";
    public const string UsageLogsCreate = "usage_logs.create";
    public const string LegacyUsageCapture = "legacy_usage.capture";
    public const string LegacyUsageCreate = "legacy_usage.create";
    public const string InventoryRead = "inventory.read";
    public const string InventoryExport = "inventory.export";
    public const string InventoryReadFinancial = "inventory.read_financial";
    public const string ReportsRead = "reports.read";
    public const string ReportsExport = "reports.export";
    public const string WarehouseRead = "warehouse.read";
    public const string WarehouseManage = "warehouse.manage";
    public const string WarehouseImportStock = "warehouse.import_stock";
    public const string WarehouseExportStock = "warehouse.export_stock";
    public const string WarehouseImportCatalog = "warehouse.import_catalog";
    public const string WarehouseReportRead = "warehouse.report_read";
    public const string WarehouseReportExport = "warehouse.report_export";
    public const string BiddingRead = "bidding.read";
    public const string BiddingManage = "bidding.manage";
    public const string OrganizationsRead = "organizations.read";
    public const string OrganizationsCreate = "organizations.create";
    public const string OrganizationsImport = "organizations.import";
    public const string OrganizationsUpdate = "organizations.update";
    public const string OrganizationsDelete = "organizations.delete";
    public const string PersonnelRead = "personnel.read";
    public const string PersonnelCreate = "personnel.create";
    public const string PersonnelUpdate = "personnel.update";
    public const string PersonnelDelete = "personnel.delete";
    public const string LegalDocumentsRead = "legal_documents.read";
    public const string LegalDocumentsCreate = "legal_documents.create";
    public const string LegalDocumentsUpdate = "legal_documents.update";
    public const string LegalDocumentsAttach = "legal_documents.attach";
    public const string LegalDocumentsDelete = "legal_documents.delete";
    public const string DigitalSigningPreview = "digital_signing.preview";
    public const string DigitalSigningUse = "digital_signing.use";
    public const string MasterDataRead = "master_data.read";
    public const string MasterDataCreate = "master_data.create";
    public const string MasterDataUpdate = "master_data.update";
    public const string MasterDataDelete = "master_data.delete";
    public const string UsersRead = "users.read";
    public const string UsersCreate = "users.create";
    public const string UsersUpdate = "users.update";
    public const string UsersDelete = "users.delete";
    public const string RolesRead = "roles.read";
    public const string RolesManage = "roles.manage";
    public const string UsersAssignRole = "users.assign_role";
    public const string NotificationsRead = "notifications.read";
    public const string NotificationsMarkRead = "notifications.mark_read";
    public const string AuditLogsRead = "audit_logs.read";

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
    {
        DashboardRead,
        DevicesRead,
        DevicesCreate,
        DevicesUpdate,
        DevicesDelete,
        DevicesImport,
        DevicesExport,
        DevicesTransfer,
        DevicesPrint,
        DeviceFilesManage,
        DeviceDocumentsUpdate,
        DeviceSuppliesManage,
        DeviceSuppliesImport,
        DeviceEventsRead,
        DeviceEventsCreate,
        DeviceEventsUpdate,
        DeviceEventsAttach,
        EventKeywordsRead,
        EventKeywordsCreate,
        UsageLogsRead,
        UsageLogsCreate,
        LegacyUsageCapture,
        LegacyUsageCreate,
        InventoryRead,
        InventoryExport,
        InventoryReadFinancial,
        ReportsRead,
        ReportsExport,
        WarehouseRead,
        WarehouseManage,
        WarehouseImportStock,
        WarehouseExportStock,
        WarehouseImportCatalog,
        WarehouseReportRead,
        WarehouseReportExport,
        BiddingRead,
        BiddingManage,
        OrganizationsRead,
        OrganizationsCreate,
        OrganizationsImport,
        OrganizationsUpdate,
        OrganizationsDelete,
        PersonnelRead,
        PersonnelCreate,
        PersonnelUpdate,
        PersonnelDelete,
        LegalDocumentsRead,
        LegalDocumentsCreate,
        LegalDocumentsUpdate,
        LegalDocumentsAttach,
        LegalDocumentsDelete,
        DigitalSigningPreview,
        DigitalSigningUse,
        MasterDataRead,
        MasterDataCreate,
        MasterDataUpdate,
        MasterDataDelete,
        UsersRead,
        UsersCreate,
        UsersUpdate,
        UsersDelete,
        RolesRead,
        RolesManage,
        UsersAssignRole,
        NotificationsRead,
        NotificationsMarkRead,
        AuditLogsRead,
    });
}
