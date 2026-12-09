using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QLTBYT.API.Authorization;
using QLTBYT.API.Data;
using QLTBYT.API.Helpers;
using QLTBYT.API.Models.Common;
using QLTBYT.API.Models.DTOs.Report;
using QLTBYT.API.Models.DTOs.Bidding;
using QLTBYT.API.Models.DTOs.Device;
using QLTBYT.API.Models.DTOs.Master;
using QLTBYT.API.Models.DTOs.Dashboard;
using QLTBYT.API.Models.DTOs.Notification;
using QLTBYT.API.Models.DTOs.Auth;
using QLTBYT.API.Models.DTOs.User;
using System.Text.Json;
using QLTBYT.API.Models.DTOs.Warehouse;
using QLTBYT.API.Models.Domain;
using QLTBYT.API.Models.Domain.Warehouse;
using QLTBYT.API.Services;
using QLTBYT.API.Tests.Infrastructure;

namespace QLTBYT.API.Tests.Step0;

[Collection("DatabaseIntegration")]
[Trait("Category", "Database")]
public class DevicePermissionPilotTests
{
    [Fact]
    public async Task ExistingTokenUsesCurrentPermissionsAndDepartment()
    {
        var connection = new SqlConnectionStringBuilder(TestConnectionStrings.Resolve())
        {
            InitialCatalog = $"QLTBYTDevicePilot_{Guid.NewGuid():N}"
        };
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connection.ConnectionString).Options);
        Assert.True(await db.Database.EnsureCreatedAsync());
        try
        {
            var ownDepartment = new Organization { Name = "Khoa A" };
            var otherDepartment = new Organization { Name = "Khoa B" };
            var role = new Role { Code = "PILOT_READER", Name = "Chỉ xem thiết bị" };
            var type = new DeviceType { Name = "Thiết bị thử nghiệm" };
            var status = new DeviceStatus { Id = 1, Name = "Đang sử dụng" };
            var read = new Permission { Code = PermissionCodes.DevicesRead, Name = "Xem", Group = "Thiết bị" };
            var update = new Permission { Code = PermissionCodes.DevicesUpdate, Name = "Sửa", Group = "Thiết bị" };
            var export = new Permission { Code = PermissionCodes.DevicesExport, Name = "Xuất", Group = "Thiết bị" };
            db.AddRange(ownDepartment, otherDepartment, role, type, status, read, update, export);
            await db.SaveChangesAsync();
            var own = new Device { Name = "Thiết bị A", OrganizationId = ownDepartment.Id, TotalAmount = "1500000" };
            var other = new Device { Name = "Thiết bị B", OrganizationId = otherDepartment.Id, TotalAmount = "2500000" };
            var user = new UserAccount
            {
                Username = "device-pilot",
                Password = PasswordHasher.Hash("DevicePilot@123"),
                RoleId = role.Id,
                OrganizationIds = ownDepartment.Id.ToString()
            };
            var readLink = new RolePermission { RoleId = role.Id, PermissionId = read.Id };
            db.AddRange(own, other, user, readLink);
            await db.SaveChangesAsync();

            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("ConnectionStrings:DefaultConnection", connection.ConnectionString);
                builder.UseSetting("Authorization:DevicePermissionsEnabled", "true");
                builder.UseSetting("JwtSettings:SecretKey", "QLTBYT-Device-Pilot-Tests-Secret-Key-Only");
            });
            using var client = factory.CreateClient();
            Assert.True(factory.Services.GetRequiredService<DeviceAuthorization>().Enabled);
            using var login = await client.PostAsJsonAsync("/api/auth/login",
                new LoginRequest { Username = user.Username, Password = "DevicePilot@123" });
            login.EnsureSuccessStatusCode();
            var signedIn = (await login.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;
            Assert.Equal(role.Id, signedIn.User.AssignedRole!.Id);
            Assert.Equal(PermissionCodes.DevicesRead, Assert.Single(signedIn.User.Permissions));
            // Simulate a token issued when this account held legacy admin privileges.
            var staleUser = new UserAccount { Id = user.Id, Username = user.Username, Admin = 1 };
            var token = factory.Services.GetRequiredService<JwtHelper>().GenerateToken(staleUser);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            await CheckInventoryAsync(client, db, role.Id, own.Id);
            await CheckOrganizationsAndPersonnelAsync(client, db, role.Id, ownDepartment.Id, otherDepartment.Id);
            await CheckWarehouseAndBiddingAsync(client, db, role.Id, own, other);
            await CheckLegalAndSigningAsync(client, db, role.Id, user.Id, own.Id, other.Id,
                factory.Services.GetRequiredService<PrintSigningSessions>());
            await CheckMasterDataAndAuditAsync(client, db, role.Id);

            var ownRoute = $"/api/devices/{own.Id}";
            var otherRoute = $"/api/devices/{other.Id}";
            await CheckProtectedFilesAsync(factory, client, own.Id, other.Id);
            await ExpectAsync(await client.GetAsync(ownRoute), HttpStatusCode.OK);
            await ExpectAsync(await client.GetAsync(otherRoute), HttpStatusCode.NotFound);
            await ExpectAsync(await client.DeleteAsync(ownRoute), HttpStatusCode.Forbidden);
            const string exportRoute = "/api/reports/devices/export";
            await ExpectAsync(await client.GetAsync(exportRoute), HttpStatusCode.Forbidden);
            await ExpectAsync(await client.GetAsync("/api/events"), HttpStatusCode.Forbidden);
            await ExpectAsync(await client.GetAsync("/api/usage-logs"), HttpStatusCode.Forbidden);
            var body = new { name = "Thiết bị A đã sửa", organizationId = ownDepartment.Id,
                typeId = type.Id, statusId = status.Id };
            await ExpectAsync(await client.PutAsJsonAsync(ownRoute, body), HttpStatusCode.Forbidden);

            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = update.Id });
            await db.SaveChangesAsync();
            await ExpectAsync(await client.PutAsJsonAsync(otherRoute, body), HttpStatusCode.NotFound);
            await ExpectAsync(await client.PutAsJsonAsync(ownRoute, new
            {
                name = "Không được chuyển",
                organizationId = otherDepartment.Id,
                typeId = type.Id,
                statusId = status.Id
            }), HttpStatusCode.NotFound);
            await ExpectAsync(await client.PutAsJsonAsync(ownRoute, body), HttpStatusCode.OK);

            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = export.Id });
            await db.SaveChangesAsync();
            using var file = new MemoryStream(await client.GetByteArrayAsync(exportRoute));
            using var workbook = new XLWorkbook(file);
            var sheet = workbook.Worksheet(1);
            Assert.Equal(2, sheet.RowsUsed().Count());
            Assert.Equal("Thiết bị A đã sửa", sheet.Cell(2, 2).GetString());

            db.RolePermissions.Remove(readLink);
            await db.SaveChangesAsync();
            await ExpectAsync(await client.GetAsync(ownRoute), HttpStatusCode.Forbidden);
            var me = await client.GetFromJsonAsync<ApiResponse<UserInfoDto>>("/api/auth/me");
            Assert.DoesNotContain(PermissionCodes.DevicesRead, me!.Data!.Permissions);
            await CheckDashboardAndNotificationsAsync(client, db, user, ownDepartment.Id, otherDepartment.Id);
            await ExpectAsync(await client.GetAsync("/api/roles"), HttpStatusCode.Forbidden);
            await CheckRoleAdministrationAsync(factory, db, user, ownDepartment.Id);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static async Task CheckProtectedFilesAsync(WebApplicationFactory<Program> factory,
        HttpClient client, int ownDeviceId, int otherDeviceId)
    {
        using var scope = factory.Services.CreateScope();
        var root = scope.ServiceProvider.GetRequiredService<IFileStorageService>().GetRootPath();
        var folder = Path.Combine(root, ownDeviceId.ToString());
        Directory.CreateDirectory(folder);
        var name = $"permission-test-{Guid.NewGuid():N}.txt";
        var file = Path.Combine(folder, name);
        await File.WriteAllTextAsync(file, "Tệp thử nghiệm");
        try
        {
            using var anonymous = factory.CreateClient();
            await ExpectAsync(await anonymous.GetAsync($"/files/{ownDeviceId}/{name}"), HttpStatusCode.Unauthorized);
            await ExpectAsync(await client.GetAsync($"/files/{otherDeviceId}/{name}"), HttpStatusCode.NotFound);
            await ExpectAsync(await client.GetAsync($"/files/{ownDeviceId}/{name}"), HttpStatusCode.OK);
        }
        finally
        {
            File.Delete(file);
        }
    }

    private static async Task CheckRoleAdministrationAsync(
        WebApplicationFactory<Program> factory, AppDbContext db, UserAccount user, int departmentId)
    {
        var systemRole = new Role { Code = "SYSTEM_ADMIN", Name = "Quản trị hệ thống", IsSystem = true };
        db.Roles.Add(systemRole);
        await db.SaveChangesAsync();
        var adminA = new UserAccount { Username = "pilot-admin-a", RoleId = systemRole.Id, Admin = 1 };
        var adminB = new UserAccount { Username = "pilot-admin-b", RoleId = systemRole.Id, Admin = 1 };
        db.UserAccounts.AddRange(adminA, adminB);
        await db.SaveChangesAsync();
        var jwt = factory.Services.GetRequiredService<JwtHelper>();
        using var first = factory.CreateClient();
        using var second = factory.CreateClient();
        first.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt.GenerateToken(adminA));
        second.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt.GenerateToken(adminB));

        using var created = await first.PostAsJsonAsync("/api/roles", new
        {
            code = "PILOT_ASSIGNMENT", name = "Vai trò được gán",
            permissionCodes = new[] { PermissionCodes.DashboardRead }
        });
        created.EnsureSuccessStatusCode();
        var roleId = (await created.Content.ReadFromJsonAsync<ApiResponse<JsonElement>>())!.Data.GetProperty("id").GetInt32();
        await ExpectAsync(await first.PostAsJsonAsync($"/api/roles/{roleId}/update", new
        {
            name = "Vai trò đã cập nhật", permissionCodes = new[] { PermissionCodes.DevicesUpdate }
        }), HttpStatusCode.OK);
        await ExpectAsync(await first.PostAsJsonAsync($"/api/users/{user.Id}/update", new
        {
            roleId, organizationIds = departmentId.ToString()
        }), HttpStatusCode.OK);
        var account = await first.GetFromJsonAsync<ApiResponse<UserListDto>>($"/api/users/{user.Id}");
        Assert.Equal(roleId, account!.Data!.RoleId);
        Assert.Equal("Vai trò đã cập nhật", account.Data.RoleName);
        await ExpectAsync(await first.PostAsJsonAsync($"/api/roles/{roleId}/status", new { isActive = false }),
            HttpStatusCode.BadRequest);
        await ExpectAsync(await first.PostAsync($"/api/roles/{roleId}/delete", null), HttpStatusCode.BadRequest);
        Assert.True(await db.SystemAuditLogs.AnyAsync(log => log.UserId == adminA.Id));

        // The same shared administration lock is used for both requests.
        var results = await Task.WhenAll(
            first.PostAsJsonAsync($"/api/users/{adminA.Id}/update", new { roleId }),
            second.PostAsJsonAsync($"/api/users/{adminB.Id}/update", new { roleId }));
        try
        {
            Assert.Single(results.Where(r => r.StatusCode == HttpStatusCode.OK));
            Assert.Single(results.Where(r => r.StatusCode == HttpStatusCode.BadRequest));
            Assert.Equal(1, await db.UserAccounts.CountAsync(account => account.RoleId == systemRole.Id));
        }
        finally
        {
            foreach (var response in results) response.Dispose();
        }
    }

    private static async Task CheckDashboardAndNotificationsAsync(
        HttpClient client, AppDbContext db, UserAccount user, int ownDepartment, int otherDepartment)
    {
        const string dashboard = "/api/dashboard/summary";
        const string notifications = "/api/notifications";
        await ExpectAsync(await client.GetAsync(dashboard), HttpStatusCode.Forbidden);
        await ExpectAsync(await client.GetAsync(notifications), HttpStatusCode.Forbidden);
        await GrantAsync(db, user.RoleId!.Value, PermissionCodes.DashboardRead, PermissionCodes.NotificationsRead);

        var before = await client.GetFromJsonAsync<ApiResponse<DashboardSummaryDto>>(dashboard);
        Assert.Equal(ownDepartment, Assert.Single(before!.Data!.ByOrganization).OrganizationId);
        user.OrganizationIds = otherDepartment.ToString();
        await db.SaveChangesAsync();
        var after = await client.GetFromJsonAsync<ApiResponse<DashboardSummaryDto>>(dashboard);
        Assert.Equal(otherDepartment, Assert.Single(after!.Data!.ByOrganization).OrganizationId);

        var own = new Notification { Id = 1, Title = "Thông báo A", CreatedAt = DateTime.UtcNow };
        var other = new Notification { Id = 2, Title = "Thông báo B", CreatedAt = DateTime.UtcNow };
        var ownStatus = new NotificationReadStatus { Id = 1, NotificationId = own.Id, UserId = user.Id, ReadStatus = 0 };
        var otherStatus = new NotificationReadStatus { Id = 2, NotificationId = other.Id, UserId = user.Id + 1, ReadStatus = 0 };
        db.AddRange(own, other, ownStatus, otherStatus);
        await db.SaveChangesAsync();
        var list = await client.GetFromJsonAsync<ApiResponse<List<NotificationDto>>>(notifications);
        Assert.Equal(own.Id, Assert.Single(list!.Data!).Id);

        await ExpectAsync(await client.PutAsync(notifications + "/read-all", null), HttpStatusCode.Forbidden);
        await GrantAsync(db, user.RoleId.Value, PermissionCodes.NotificationsMarkRead);
        await ExpectAsync(await client.PutAsync($"{notifications}/{other.Id}/read", null), HttpStatusCode.OK);
        await ExpectAsync(await client.PutAsync(notifications + "/read-all", null), HttpStatusCode.OK);
        Assert.Equal(1, await db.NotificationReadStatuses.Where(s => s.Id == ownStatus.Id)
            .Select(s => s.ReadStatus).SingleAsync());
        Assert.Equal(0, await db.NotificationReadStatuses.Where(s => s.Id == otherStatus.Id)
            .Select(s => s.ReadStatus).SingleAsync());
    }

    private static async Task CheckMasterDataAndAuditAsync(HttpClient client, AppDbContext db, int roleId)
    {
        const string master = "/api/master/device-types";
        const string admin = "/api/admin/master/device-types";
        const string audit = "/api/system-logs";
        await ExpectAsync(await client.GetAsync(master), HttpStatusCode.Forbidden);
        await ExpectAsync(await client.GetAsync(audit), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.MasterDataRead);
        await ExpectAsync(await client.GetAsync(master), HttpStatusCode.OK);
        var data = new { name = "Danh mục thử nghiệm" };
        await ExpectAsync(await client.PostAsJsonAsync(admin, data), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.MasterDataCreate);
        using var created = await client.PostAsJsonAsync(admin, data);
        created.EnsureSuccessStatusCode();
        var item = (await created.Content.ReadFromJsonAsync<ApiResponse<MasterItemDto>>())!.Data!;
        var itemRoute = $"{admin}/{item.Id}";
        var change = new { name = "Danh mục đã sửa" };
        await ExpectAsync(await client.PutAsJsonAsync(itemRoute, change), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.MasterDataUpdate);
        await ExpectAsync(await client.PutAsJsonAsync(itemRoute, change), HttpStatusCode.OK);
        await ExpectAsync(await client.DeleteAsync(itemRoute), HttpStatusCode.Forbidden);
        await ExpectAsync(await client.GetAsync(audit), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.AuditLogsRead);
        await ExpectAsync(await client.GetAsync(audit), HttpStatusCode.OK);
        await ExpectAsync(await client.DeleteAsync(itemRoute), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.MasterDataDelete);
        await ExpectAsync(await client.DeleteAsync(itemRoute), HttpStatusCode.OK);
    }

    private static async Task CheckLegalAndSigningAsync(HttpClient client, AppDbContext db,
        int roleId, int userId, int ownDevice, int otherDevice, PrintSigningSessions sessions)
    {
        var own = new LegalDocument { DeviceCodes = ownDevice.ToString(), InspectionCertificate = "Hồ sơ A" };
        var shared = new LegalDocument { DeviceCodes = $"{ownDevice},{otherDevice}", InspectionCertificate = "Hồ sơ chung" };
        db.AddRange(own, shared);
        await db.SaveChangesAsync();
        var ownRoute = $"/api/legal-documents/{own.Id}";
        var sharedRoute = $"/api/legal-documents/{shared.Id}";
        await ExpectAsync(await client.GetAsync(ownRoute), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.LegalDocumentsRead);
        await ExpectAsync(await client.GetAsync(ownRoute), HttpStatusCode.OK);
        await ExpectAsync(await client.GetAsync(sharedRoute), HttpStatusCode.NotFound);
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent("%PDF-test"u8.ToArray()), "file", "test.pdf");
        await ExpectAsync(await client.PostAsync(ownRoute + "/file", form), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.LegalDocumentsAttach);
        await ExpectAsync(await client.PostAsync(sharedRoute + "/file", form), HttpStatusCode.NotFound);

        var preview = $"/api/devices/{ownDevice}/print-signing/preview/repair";
        await ExpectAsync(await client.PostAsync(preview, null), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.DigitalSigningPreview);
        await ExpectAsync(await client.PostAsync(preview, null), HttpStatusCode.OK);
        await ExpectAsync(await client.PostAsync($"/api/devices/{otherDevice}/print-signing/preview/repair", null),
            HttpStatusCode.NotFound);

        var account = new SigningAccount("pilot", "pilot");
        var ownSession = sessions.Create(userId, ownDevice, "repair", Array.Empty<byte>(), account)!;
        var foreignSession = sessions.Create(userId + 1, ownDevice, "repair", Array.Empty<byte>(), account)!;
        var outsideSession = sessions.Create(userId, otherDevice, "repair", Array.Empty<byte>(), account)!;
        var region = new SigningRegion(1, 10, 10, 100, 50);
        await ExpectAsync(await client.PostAsJsonAsync(
            $"/api/devices/{ownDevice}/print-signing/{ownSession.Id}/sign", region), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.DigitalSigningUse);
        await ExpectAsync(await client.PostAsJsonAsync(
            $"/api/devices/{otherDevice}/print-signing/{outsideSession.Id}/sign", region), HttpStatusCode.NotFound);
        await ExpectAsync(await client.PostAsync(
            $"/api/devices/{ownDevice}/print-signing/{foreignSession.Id}/status", null), HttpStatusCode.NotFound);
    }

    private static async Task CheckWarehouseAndBiddingAsync(
        HttpClient client, AppDbContext db, int roleId, Device own, Device other)
    {
        var commodity = new MedicineCommodity { Id = 1, Name = "Vật tư thử nghiệm" };
        var package = new BiddingPackage { PackageCode = "PILOT", Name = "Gói thử nghiệm" };
        db.AddRange(commodity, package);
        own.BiddingPackageCode = package.PackageCode;
        other.BiddingPackageCode = package.PackageCode;
        await db.SaveChangesAsync();

        const string warehouse = "/api/warehouse";
        var bidding = $"/api/bidding/{package.Id}";
        await ExpectAsync(await client.GetAsync(warehouse + "/commodities"), HttpStatusCode.Forbidden);
        await ExpectAsync(await client.GetAsync(bidding), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.WarehouseRead, PermissionCodes.BiddingRead);

        await ExpectAsync(await client.GetAsync(warehouse + "/commodities"), HttpStatusCode.OK);
        await ExpectAsync(await client.GetAsync(warehouse + "/report"), HttpStatusCode.Forbidden);
        var import = new { commodityId = commodity.Id, quantity = 10 };
        await ExpectAsync(await client.PostAsJsonAsync(warehouse + "/imports", import), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.WarehouseImportStock);
        using var imported = await client.PostAsJsonAsync(warehouse + "/imports", import);
        imported.EnsureSuccessStatusCode();
        var stock = (await imported.Content.ReadFromJsonAsync<ApiResponse<StockImportDto>>())!.Data!;
        var export = new { importId = stock.Id, quantity = 3 };
        await ExpectAsync(await client.PostAsJsonAsync(warehouse + "/exports", export), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.WarehouseExportStock);
        await ExpectAsync(await client.PostAsJsonAsync(warehouse + "/exports", export), HttpStatusCode.OK);
        Assert.Equal(7, await db.StockImports.Where(i => i.Id == stock.Id).Select(i => i.StockBalance).SingleAsync());

        var summary = await client.GetFromJsonAsync<ApiResponse<BiddingPackageDto>>(bidding);
        Assert.Equal(1, summary!.Data!.DeviceCount);
        var devices = await client.GetFromJsonAsync<ApiResponse<List<DeviceListDto>>>(bidding + "/devices");
        Assert.Equal(own.Id, Assert.Single(devices!.Data!).Id);
        var edit = new { name = "Gói đã sửa" };
        await ExpectAsync(await client.PutAsJsonAsync(bidding, edit), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.BiddingManage);
        await ExpectAsync(await client.PutAsJsonAsync(bidding, edit), HttpStatusCode.OK);
    }

    private static async Task CheckOrganizationsAndPersonnelAsync(
        HttpClient client, AppDbContext db, int roleId, int ownDepartment, int otherDepartment)
    {
        var own = new Personnel { FullName = "Nhân sự A", OrganizationId = ownDepartment };
        var other = new Personnel { FullName = "Nhân sự B", OrganizationId = otherDepartment };
        db.PersonnelRecords.AddRange(own, other);
        await db.SaveChangesAsync();

        var ownOrgRoute = $"/api/organizations/{ownDepartment}";
        var otherOrgRoute = $"/api/organizations/{otherDepartment}";
        var ownPersonnelRoute = $"/api/personnel/{own.Id}";
        var otherPersonnelRoute = $"/api/personnel/{other.Id}";
        await ExpectAsync(await client.GetAsync(ownOrgRoute), HttpStatusCode.Forbidden);
        await ExpectAsync(await client.GetAsync(ownPersonnelRoute), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.OrganizationsRead, PermissionCodes.PersonnelRead);
        await ExpectAsync(await client.GetAsync(ownOrgRoute), HttpStatusCode.OK);
        await ExpectAsync(await client.GetAsync(ownPersonnelRoute), HttpStatusCode.OK);
        await ExpectAsync(await client.GetAsync(otherOrgRoute), HttpStatusCode.NotFound);
        await ExpectAsync(await client.GetAsync(otherPersonnelRoute), HttpStatusCode.NotFound);

        var orgEdit = new { name = "Khoa A cập nhật" };
        var personnelEdit = new { fullName = "Nhân sự A cập nhật", organizationId = ownDepartment };
        await ExpectAsync(await client.PutAsJsonAsync(ownOrgRoute, orgEdit), HttpStatusCode.Forbidden);
        await ExpectAsync(await client.PutAsJsonAsync(ownPersonnelRoute, personnelEdit), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.OrganizationsUpdate, PermissionCodes.PersonnelUpdate);
        await ExpectAsync(await client.PutAsJsonAsync(otherOrgRoute, orgEdit), HttpStatusCode.NotFound);
        await ExpectAsync(await client.PutAsJsonAsync(otherPersonnelRoute, personnelEdit), HttpStatusCode.NotFound);
        await ExpectAsync(await client.PutAsJsonAsync(ownPersonnelRoute, new
        {
            fullName = "Không được chuyển",
            organizationId = otherDepartment
        }), HttpStatusCode.NotFound);
        await ExpectAsync(await client.PutAsJsonAsync(ownOrgRoute, orgEdit), HttpStatusCode.OK);
        await ExpectAsync(await client.PutAsJsonAsync(ownPersonnelRoute, personnelEdit), HttpStatusCode.OK);
    }

    private static async Task CheckInventoryAsync(HttpClient client, AppDbContext db, int roleId, int ownDeviceId)
    {
        const string inventory = "/api/asset-inventory";
        const string report = "/api/reports/devices/summary";
        const string reportExport = "/api/reports/assets/export";
        await ExpectAsync(await client.GetAsync(inventory), HttpStatusCode.Forbidden);
        await ExpectAsync(await client.GetAsync(report), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.InventoryRead, PermissionCodes.ReportsRead);

        var hidden = await ReadInventoryAsync(inventory + "?minAmount=999999999");
        Assert.Equal(ownDeviceId, hidden.Id);
        Assert.Null(hidden.TotalAmount);
        await ExpectAsync(await client.GetAsync(report), HttpStatusCode.OK);
        await ExpectAsync(await client.GetAsync(reportExport), HttpStatusCode.Forbidden);
        await ExpectAsync(await client.GetAsync(inventory + "/export"), HttpStatusCode.Forbidden);
        await GrantAsync(db, roleId, PermissionCodes.InventoryExport);

        using (var file = new MemoryStream(await client.GetByteArrayAsync(inventory + "/export")))
        using (var workbook = new XLWorkbook(file))
        {
            var sheet = workbook.Worksheet(1);
            Assert.Equal(2, sheet.RowsUsed().Count());
            Assert.DoesNotContain(sheet.Row(1).CellsUsed(), c => c.GetString() == "Nguyên giá");
        }

        await GrantAsync(db, roleId, PermissionCodes.InventoryReadFinancial);
        Assert.Equal(1500000d, (await ReadInventoryAsync(inventory)).TotalAmount);
        using (var file = new MemoryStream(await client.GetByteArrayAsync(inventory + "/export")))
        using (var workbook = new XLWorkbook(file))
        {
            var sheet = workbook.Worksheet(1);
            Assert.Equal("Nguyên giá", sheet.Cell(1, 9).GetString());
            Assert.Equal(1500000d, sheet.Cell(2, 9).GetDouble());
        }

        async Task<KiemkeAssetRowDto> ReadInventoryAsync(string route)
        {
            var response = await client.GetFromJsonAsync<ApiResponse<PagedResult<KiemkeAssetRowDto>>>(route);
            return Assert.Single(response!.Data!.Items);
        }

    }

    private static async Task GrantAsync(AppDbContext db, int roleId, params string[] codes)
    {
        var permissions = codes.Select(code => new Permission { Code = code, Name = code, Group = "Pilot" }).ToArray();
        db.Permissions.AddRange(permissions);
        await db.SaveChangesAsync();
        db.RolePermissions.AddRange(permissions.Select(p => new RolePermission { RoleId = roleId, PermissionId = p.Id }));
        await db.SaveChangesAsync();
    }

    private static async Task ExpectAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        using (response)
            Assert.True(response.StatusCode == expected,
                $"Expected {expected}, received {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }
}
