using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using QLTBYT.API.Models.Common;
using QLTBYT.API.Models.DTOs.Auth;
using QLTBYT.API.Models.DTOs.Report;
using QLTBYT.API.Tests.Infrastructure;

namespace QLTBYT.API.Tests.Phase3;

[Collection("DatabaseIntegration")]
[Trait("Category", "Database")]
public class KiemkeInventoryTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public KiemkeInventoryTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection", TestConnectionStrings.Resolve());
            builder.UseSetting("JwtSettings:SecretKey", "QLTBYT-TEST-Secret-Key-At-Least-32-Characters");
            builder.UseSetting("JwtSettings:Issuer", "QLTBYT-API");
            builder.UseSetting("JwtSettings:Audience", "QLTBYT-Frontend");
            builder.UseSetting(Microsoft.AspNetCore.Hosting.WebHostDefaults.EnvironmentKey, "Development");
        });
    }

    [Fact]
    public async Task User_Excel_Omits_Financial_Columns_That_The_Screen_Hides()
    {
        var user = await CreateClientAsync("user");
        var export = await user.GetAsync("/api/asset-inventory/export?page=1&pageSize=5000");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        var userBook = await export.Content.ReadAsByteArrayAsync();
        var userText = ReadWorkbookText(userBook);
        Assert.DoesNotContain("Nguyên giá", userText);
        Assert.DoesNotContain("Khấu hao", userText);

        var admin = await CreateClientAsync("admin");
        var adminExport = await admin.GetAsync("/api/asset-inventory/export?page=1&pageSize=5000");
        Assert.Equal(HttpStatusCode.OK, adminExport.StatusCode);
        var adminText = ReadWorkbookText(await adminExport.Content.ReadAsByteArrayAsync());
        Assert.Contains("Nguyên giá", adminText);
        Assert.Contains("Khấu hao", adminText);
    }

    [Fact]
    public async Task MaxAmount_Zero_Keeps_Only_Assets_Worth_At_Most_Zero()
    {
        var admin = await CreateClientAsync("admin");
        var all = await admin.GetFromJsonAsync<ApiResponse<PagedResult<KiemkeAssetRowDto>>>(
            "/api/asset-inventory?page=1&pageSize=500");
        var capped = await admin.GetFromJsonAsync<ApiResponse<PagedResult<KiemkeAssetRowDto>>>(
            "/api/asset-inventory?page=1&pageSize=500&maxAmount=0");

        Assert.NotNull(all?.Data);
        Assert.NotNull(capped?.Data);
        Assert.Contains(all!.Data!.Items, row => (row.TotalAmount ?? 0) > 0);
        Assert.All(capped!.Data!.Items, row => Assert.True((row.TotalAmount ?? 0) <= 0));
        Assert.True(capped.Data.TotalCount < all.Data.TotalCount);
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

    private static string ReadWorkbookText(byte[] xlsx)
    {
        using var stream = new MemoryStream(xlsx);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        var text = new StringBuilder();
        foreach (var entry in zip.Entries)
        {
            if (!entry.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                continue;
            using var reader = new StreamReader(entry.Open());
            text.Append(reader.ReadToEnd());
        }
        return text.ToString();
    }
}
