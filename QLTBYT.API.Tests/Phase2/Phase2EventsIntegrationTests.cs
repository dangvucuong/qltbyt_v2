using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using QLTBYT.API.Models.Common;
using QLTBYT.API.Models.DTOs.Device;
using QLTBYT.API.Models.DTOs.Event;
using QLTBYT.API.Models.DTOs.Organization;
using QLTBYT.API.Models.DTOs.Auth;
using QLTBYT.API.Tests.Infrastructure;

namespace QLTBYT.API.Tests.Phase2;

[Collection("DatabaseIntegration")]
[Trait("Category", "Database")]
public class Phase2EventsIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public Phase2EventsIntegrationTests(WebApplicationFactory<Program> factory)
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
    public async Task User_Can_Create_Event_And_Technician_Can_Resolve()
    {
        var userClient = await CreateClientAsync("user");
        var devices = await userClient.GetFromJsonAsync<ApiResponse<PagedResult<DeviceListDto>>>(
            "/api/devices?search=TB-DEMO-001");
        var deviceId = devices!.Data!.Items.First().Id;

        var create = await userClient.PostAsJsonAsync($"/api/devices/{deviceId}/events", new CreateDeviceEventRequest
        {
            EventTypeId = 1,
            Content = "Test su co phase 2",
            Keyword = "Bao hong"
        });
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<ApiResponse<EventDetailDto>>();
        Assert.True(created!.Success);
        var eventId = created.Data!.Id;

        var techClient = await CreateClientAsync("kythuat");
        var list = await techClient.GetFromJsonAsync<ApiResponse<PagedResult<EventListDto>>>("/api/events?statusId=1");
        Assert.True(list!.Data!.TotalCount >= 1);

        var resolve = await techClient.PutAsJsonAsync($"/api/events/{eventId}", new ResolveEventRequest
        {
            ResolutionContent = "Da xu ly test",
            Cost = 0
        });
        Assert.Equal(HttpStatusCode.OK, resolve.StatusCode);
    }

    [Fact]
    public async Task Resolve_Keeps_Original_Report_And_Stores_Resolution_Separately()
    {
        var client = await CreateClientAsync("kythuat");
        var devices = await client.GetFromJsonAsync<ApiResponse<PagedResult<DeviceListDto>>>("/api/devices?page=1&pageSize=1");
        var deviceId = devices!.Data!.Items.First().Id;
        const string report = "May khong len nguon khi bam nut";
        const string resolution = "Da thay nguon va chay lai";
        int? eventId = null;
        try
        {
            var create = await client.PostAsJsonAsync($"/api/devices/{deviceId}/events", new CreateDeviceEventRequest
            {
                EventTypeId = 1,
                Content = report
            });
            Assert.Equal(HttpStatusCode.OK, create.StatusCode);
            var created = await create.Content.ReadFromJsonAsync<ApiResponse<EventDetailDto>>();
            eventId = created!.Data!.Id;

            var resolve = await client.PutAsJsonAsync($"/api/events/{eventId}", new ResolveEventRequest
            {
                ResolutionContent = resolution,
                Cost = 0
            });
            Assert.Equal(HttpStatusCode.OK, resolve.StatusCode);

            var saved = await client.GetFromJsonAsync<ApiResponse<EventDetailDto>>($"/api/events/{eventId}");
            Assert.Equal(report, saved!.Data!.Content);
            Assert.Equal(resolution, saved.Data.ResolutionContent);
            Assert.Equal(2, saved.Data.StatusId);
        }
        finally
        {
            if (eventId.HasValue)
                await DeleteEventAsync(eventId.Value);
        }
    }

    [Fact]
    public async Task Transfer_Is_Recorded_As_Completed_History()
    {
        var client = await CreateClientAsync("kythuat");
        var devices = await client.GetFromJsonAsync<ApiResponse<PagedResult<DeviceListDto>>>("/api/devices?page=1&pageSize=1");
        var deviceId = devices!.Data!.Items.First().Id;
        var before = await client.GetFromJsonAsync<ApiResponse<DeviceDetailDto>>($"/api/devices/{deviceId}");
        var fromOrg = before!.Data!.OrganizationId!.Value;
        var orgs = await client.GetFromJsonAsync<ApiResponse<List<OrganizationListDto>>>("/api/organizations");
        var target = orgs!.Data!.First(o => o.Id != fromOrg);
        const string note = "Chuyen giao kiem thu tu dong";
        try
        {
            var transfer = await client.PostAsJsonAsync($"/api/devices/{deviceId}/transfer", new TransferDeviceRequest
            {
                ToOrganizationId = target.Id,
                Note = note
            });
            Assert.Equal(HttpStatusCode.OK, transfer.StatusCode);

            var events = await client.GetFromJsonAsync<ApiResponse<PagedResult<EventListDto>>>(
                $"/api/events?deviceId={deviceId}&pageSize=50");
            var row = events!.Data!.Items.Single(e => e.TypeId == 4 && e.Content != null && e.Content.Contains(note));
            Assert.Equal(2, row.StatusId);
            Assert.Equal("Đã chuyển giao", row.StatusName);
            Assert.Equal("Chuyển giao thiết bị", row.TypeName);
        }
        finally
        {
            await client.PostAsJsonAsync($"/api/devices/{deviceId}/transfer", new TransferDeviceRequest
            {
                ToOrganizationId = fromOrg,
                Note = "Hoan tac kiem thu"
            });
            await DeleteEventsByNoteAsync(deviceId, note);
            await DeleteEventsByNoteAsync(deviceId, "Hoan tac kiem thu");
        }
    }

    private static async Task DeleteEventAsync(int eventId)
    {
        await using var connection = new Microsoft.Data.SqlClient.SqlConnection(TestConnectionStrings.Resolve());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM LogThietbi WHERE ID = @id";
        command.Parameters.AddWithValue("@id", eventId);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task DeleteEventsByNoteAsync(int deviceId, string note)
    {
        await using var connection = new Microsoft.Data.SqlClient.SqlConnection(TestConnectionStrings.Resolve());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM LogThietbi WHERE MaTB = @id AND Noidung LIKE @note";
        command.Parameters.AddWithValue("@id", deviceId);
        command.Parameters.AddWithValue("@note", "%" + note + "%");
        await command.ExecuteNonQueryAsync();
    }
}
