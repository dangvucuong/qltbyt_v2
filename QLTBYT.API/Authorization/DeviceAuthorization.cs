using Microsoft.AspNetCore.Authorization;

namespace QLTBYT.API.Authorization;

public sealed record DeviceAuthorization(bool Enabled)
{
    public const string PolicyPrefix = "device-permission:";
    public const string EventFilesPolicy = "device-event-files";

    public void Register(AuthorizationOptions options)
    {
        AddPolicies("AllUsers", PermissionCodes.DevicesRead, PermissionCodes.DevicesUpdate,
            PermissionCodes.DeviceEventsCreate, PermissionCodes.DeviceEventsAttach, PermissionCodes.DeviceEventsRead,
            PermissionCodes.UsageLogsRead, PermissionCodes.InventoryRead, PermissionCodes.InventoryExport,
            PermissionCodes.OrganizationsRead, PermissionCodes.MasterDataRead, PermissionCodes.DashboardRead,
            PermissionCodes.NotificationsRead, PermissionCodes.NotificationsMarkRead,
            PermissionCodes.LegacyUsageCapture, PermissionCodes.LegacyUsageCreate);
        AddPolicies("TechnicianAndAbove", PermissionCodes.DevicesCreate, PermissionCodes.DevicesImport,
            PermissionCodes.DevicesTransfer, PermissionCodes.DeviceFilesManage, PermissionCodes.DeviceDocumentsUpdate,
            PermissionCodes.DeviceSuppliesManage, PermissionCodes.DeviceSuppliesImport, PermissionCodes.UsageLogsCreate,
            PermissionCodes.EventKeywordsRead, PermissionCodes.EventKeywordsCreate, PermissionCodes.DeviceEventsUpdate,
            PermissionCodes.PersonnelRead, PermissionCodes.PersonnelCreate, PermissionCodes.PersonnelUpdate,
            PermissionCodes.PersonnelDelete, PermissionCodes.LegalDocumentsRead, PermissionCodes.LegalDocumentsCreate,
            PermissionCodes.LegalDocumentsUpdate, PermissionCodes.LegalDocumentsAttach,
            PermissionCodes.DigitalSigningPreview, PermissionCodes.DigitalSigningUse);
        AddPolicies("AdminOnly", PermissionCodes.DevicesDelete, PermissionCodes.OrganizationsCreate,
            PermissionCodes.OrganizationsImport, PermissionCodes.OrganizationsUpdate, PermissionCodes.OrganizationsDelete,
            PermissionCodes.BiddingManage, PermissionCodes.LegalDocumentsDelete,
            PermissionCodes.MasterDataCreate, PermissionCodes.MasterDataUpdate, PermissionCodes.MasterDataDelete,
            PermissionCodes.AuditLogsRead);
        AddPolicies("BiddingAccess", PermissionCodes.BiddingRead);
        AddPolicies("WarehouseAccess", PermissionCodes.WarehouseRead, PermissionCodes.WarehouseManage,
            PermissionCodes.WarehouseImportCatalog, PermissionCodes.WarehouseImportStock,
            PermissionCodes.WarehouseExportStock, PermissionCodes.WarehouseReportRead);
        AddPolicies("ReportsAccess", PermissionCodes.DevicesExport, PermissionCodes.ReportsExport,
            PermissionCodes.ReportsRead, PermissionCodes.WarehouseReportExport, PermissionCodes.DevicesPrint);

        if (Enabled)
            options.AddPolicy(EventFilesPolicy, policy => policy.RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(PermissionCodes.DeviceEventsAttach)));
        else
            options.AddPolicy(EventFilesPolicy, options.GetPolicy("TechnicianAndAbove")!);

        void AddPolicies(string legacyPolicy, params string[] codes)
        {
            foreach (var code in codes)
            {
                if (Enabled)
                    options.AddPolicy(PolicyPrefix + code, policy => policy.RequireAuthenticatedUser()
                        .AddRequirements(new PermissionRequirement(code)));
                else
                    options.AddPolicy(PolicyPrefix + code, options.GetPolicy(legacyPolicy)!);
            }
        }
    }
}
