using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using QLTBYT.API.Data;
using QLTBYT.API.Helpers;
using QLTBYT.API.Models.Common;
using QLTBYT.API.Models.DTOs.Auth;
using QLTBYT.API.Models.DTOs.Device;
using QLTBYT.API.Services;
using QLTBYT.API.Tests.Infrastructure;

namespace QLTBYT.API.Tests.Phase1;

[Collection("DatabaseIntegration")]
[Trait("Category", "Database")]
public class DeviceOrganizationScopeIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public DeviceOrganizationScopeIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection", TestConnectionStrings.Resolve());
            builder.UseSetting("JwtSettings:SecretKey", "QLTBYT-TEST-Secret-Key-At-Least-32-Characters");
            builder.UseSetting("JwtSettings:Issuer", "QLTBYT-API");
            builder.UseSetting("JwtSettings:Audience", "QLTBYT-Frontend");
            builder.UseSetting(Microsoft.AspNetCore.Hosting.WebHostDefaults.EnvironmentKey, "Development");
        });

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(TestConnectionStrings.Resolve())
            .Options;
        using var context = new AppDbContext(options);
        DemoSampleDataEnsurer.EnsureSampleUserPasswordsAsync(context).GetAwaiter().GetResult();
        DemoSampleDataEnsurer.EnsureDeviceStatusLabelsAsync(context).GetAwaiter().GetResult();
    }

    private async Task<HttpClient> CreateClientAsync(string username)
    {
        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = username,
            Password = "Sample@123"
        });
        var body = await login.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body!.Data!.Token);
        return client;
    }

    [Fact]
    public async Task User_Role_Sees_Only_Assigned_Organization_Devices()
    {
        var admin = await CreateClientAsync("admin");
        var adminList = await admin.GetFromJsonAsync<ApiResponse<PagedResult<DeviceListDto>>>(
            "/api/devices?pageSize=50");
        var demo002 = adminList!.Data!.Items.FirstOrDefault(d => d.DeviceCode == "TB-DEMO-002");
        Assert.NotNull(demo002);

        var userClient = await CreateClientAsync("user");
        var me = await userClient.GetFromJsonAsync<ApiResponse<UserInfoDto>>("/api/auth/me");
        var allowed = OrganizationScopeHelper.ParseOrganizationIds(me!.Data!.OrganizationIds);

        var userList = await userClient.GetFromJsonAsync<ApiResponse<PagedResult<DeviceListDto>>>(
            "/api/devices?pageSize=50");
        Assert.NotNull(userList?.Data);
        Assert.All(userList.Data.Items, d =>
            Assert.True(d.OrganizationId.HasValue && allowed.Contains(d.OrganizationId.Value)));

        var getOther = await userClient.GetAsync($"/api/devices/{demo002!.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getOther.StatusCode);
    }

    [Fact]
    public async Task ExcelImport_ReportsEveryInvalidRow_AndSavesNothing()
    {
        using var client = await CreateClientAsync("admin");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(TestConnectionStrings.Resolve()).Options;
        using var context = new AppDbContext(options);
        var existingCode = await context.Devices
            .Where(device => device.DeviceCode != null && device.DeviceCode.Trim() != "")
            .Select(device => device.DeviceCode!).FirstAsync();
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Dữ liệu");
        var newCode = $"QA-{Guid.NewGuid():N}";
        var duplicateCode = $"QA-{Guid.NewGuid():N}";
        sheet.Cell(1, 1).InsertData(new[]
        {
            new[] { "Mã thiết bị", "Tên thiết bị", "Ngày tiếp nhận" },
            new[] { newCode, "Dòng hợp lệ", "01/02/2026" },
            new[] { duplicateCode, "Dòng trùng đầu", "31/02/2026" },
            new[] { duplicateCode.ToLowerInvariant(), "Dòng trùng sau", "01/02/2026" },
            new[] { existingCode, "Thiết bị đã tồn tại", "01/02/2026" }
        });
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        using var form = new MultipartFormDataContent();
        form.Add(new StreamContent(stream), "file", "devices.xlsx");

        using var response = await client.PostAsync("/api/devices/import", form);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<ExcelImportReport>>();
        Assert.False(body!.Success);
        Assert.Collection(body.Data!.Rows,
            row => Assert.Empty(row.Issues),
            row => Assert.Equal(new[] { "Mã thiết bị", "Ngày tiếp nhận" }, row.Issues.Select(issue => issue.Column)),
            row => Assert.Equal("Mã thiết bị", Assert.Single(row.Issues).Column),
            row => Assert.Contains("đã tồn tại", Assert.Single(row.Issues).Message));
        Assert.All(body.Data.Rows.SelectMany(row => row.Issues), issue => Assert.False(string.IsNullOrWhiteSpace(issue.Fix)));

        var list = await client.GetFromJsonAsync<ApiResponse<PagedResult<DeviceListDto>>>($"/api/devices?search={newCode}");
        Assert.Empty(list!.Data!.Items);
    }

    [Fact]
    public async Task Admin_Sees_All_Demo_Organizations()
    {
        var admin = await CreateClientAsync("admin");
        var list = await admin.GetFromJsonAsync<ApiResponse<PagedResult<DeviceListDto>>>(
            "/api/devices?pageSize=50&search=TB-DEMO");
        var codes = list!.Data!.Items.Select(i => i.DeviceCode).ToList();
        Assert.Contains("TB-DEMO-001", codes);
        Assert.Contains("TB-DEMO-002", codes);
    }

    [Theory]
    [InlineData(true, "/api/organizations/import")]
    [InlineData(false, "/api/warehouse/commodities/import")]
    public async Task CatalogExcelImport_ReportsAllRowsWithoutSaving(bool department, string endpoint)
    {
        using var client = await CreateClientAsync("admin");
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Dữ liệu");
        var key = $"QA-{Guid.NewGuid():N}"[..15];
        var duplicate = key + "-D";
        sheet.Cell(1, 1).InsertData(department
            ? new[]
            {
                new[] { "Tên khoa phòng", "Loại đơn vị", "Điện thoại", "Email", "Địa chỉ", "Mã số thuế" },
                new[] { key, "", "", "qa@example.com" },
                new[] { duplicate, "Loại không tồn tại " + key, "", "email-sai" },
                new[] { duplicate.ToLowerInvariant(), "", "", "" },
                new[] { "", "", "", "qa@example.com" }
            }
            : new[]
            {
                new[] { "Mã vật tư", "Tên vật tư", "Hoạt chất" },
                new[] { key, "Gạc", "" },
                new[] { duplicate, "", new string('X', 101) },
                new[] { duplicate.ToLowerInvariant(), "Găng tay", "" },
                new[] { "", "Khẩu trang", "" }
            });
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        using var form = new MultipartFormDataContent();
        form.Add(new StreamContent(stream), "file", "catalog.xlsx");

        using var response = await client.PostAsync(endpoint, form);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<ExcelImportReport>>();
        Assert.False(body!.Success);
        Assert.Collection(body.Data!.Rows,
            row => Assert.Empty(row.Issues),
            row => Assert.Equal(3, row.Issues.Count),
            row => Assert.Single(row.Issues),
            row => Assert.Single(row.Issues));
        Assert.All(body.Data.Rows.SelectMany(row => row.Issues), issue => Assert.False(string.IsNullOrWhiteSpace(issue.Fix)));

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(TestConnectionStrings.Resolve()).Options;
        using var context = new AppDbContext(options);
        Assert.False(department
            ? await context.Organizations.AnyAsync(row => row.Name == key)
            : await context.MedicineCommodities.AnyAsync(row => row.Code == key));
    }
}
