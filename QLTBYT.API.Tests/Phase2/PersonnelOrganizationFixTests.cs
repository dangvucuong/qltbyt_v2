using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using QLTBYT.API.Models.Common;
using QLTBYT.API.Models.DTOs.Auth;
using QLTBYT.API.Models.DTOs.Organization;
using QLTBYT.API.Models.DTOs.Personnel;
using QLTBYT.API.Tests.Infrastructure;

namespace QLTBYT.API.Tests.Phase2;

[Collection("DatabaseIntegration")]
[Trait("Category", "Database")]
public class PersonnelOrganizationFixTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public PersonnelOrganizationFixTests(WebApplicationFactory<Program> factory)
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
    public async Task Clearing_Personnel_Organization_Is_Persisted()
    {
        var client = await CreateClientAsync();
        var orgs = await client.GetFromJsonAsync<ApiResponse<List<OrganizationListDto>>>("/api/organizations");
        var orgId = orgs!.Data!.First().Id;
        int? createdId = null;

        try
        {
            var create = await client.PostAsJsonAsync("/api/personnel", new CreatePersonnelRequest
            {
                FullName = "QA bỏ đơn vị",
                OrganizationId = orgId,
                Email = "qa.personnel@example.com"
            });
            Assert.Equal(HttpStatusCode.OK, create.StatusCode);
            var created = await create.Content.ReadFromJsonAsync<ApiResponse<PersonnelDto>>();
            createdId = created!.Data!.Id;
            Assert.Equal(orgId, created.Data.OrganizationId);

            var update = await client.PutAsJsonAsync($"/api/personnel/{createdId}", new UpdatePersonnelRequest
            {
                FullName = "QA bỏ đơn vị",
                OrganizationId = null,
                Email = "qa.personnel@example.com"
            });
            Assert.Equal(HttpStatusCode.OK, update.StatusCode);

            var reloaded = await client.GetFromJsonAsync<ApiResponse<PersonnelDto>>($"/api/personnel/{createdId}");
            Assert.True(reloaded!.Success);
            Assert.Null(reloaded.Data!.OrganizationId);
            Assert.Null(reloaded.Data.OrganizationName);
        }
        finally
        {
            if (createdId.HasValue)
                await client.DeleteAsync($"/api/personnel/{createdId}");
        }
    }

    [Fact]
    public async Task Personnel_And_Organization_Reject_Invalid_Email()
    {
        var client = await CreateClientAsync();
        const string invalid = "qa-not-an-email";

        var createPerson = await client.PostAsJsonAsync("/api/personnel", new CreatePersonnelRequest
        {
            FullName = "QA email sai",
            Email = invalid
        });
        Assert.Equal(HttpStatusCode.BadRequest, createPerson.StatusCode);

        var orgs = await client.GetFromJsonAsync<ApiResponse<List<OrganizationListDto>>>("/api/organizations");
        var orgId = orgs!.Data!.First().Id;
        int? personId = null;
        int? createdOrgId = null;

        try
        {
            var created = await client.PostAsJsonAsync("/api/personnel", new CreatePersonnelRequest
            {
                FullName = "QA email hợp lệ",
                OrganizationId = orgId,
                Email = "qa.valid@example.com"
            });
            personId = (await created.Content.ReadFromJsonAsync<ApiResponse<PersonnelDto>>())!.Data!.Id;

            var updatePerson = await client.PutAsJsonAsync($"/api/personnel/{personId}", new UpdatePersonnelRequest
            {
                FullName = "QA email hợp lệ",
                OrganizationId = orgId,
                Email = invalid
            });
            Assert.Equal(HttpStatusCode.BadRequest, updatePerson.StatusCode);

            var person = await client.GetFromJsonAsync<ApiResponse<PersonnelDto>>($"/api/personnel/{personId}");
            Assert.Equal("qa.valid@example.com", person!.Data!.Email);

            var createOrg = await client.PostAsJsonAsync("/api/organizations", new CreateOrganizationRequest
            {
                Name = "QA đơn vị email sai",
                Email = invalid
            });
            Assert.Equal(HttpStatusCode.BadRequest, createOrg.StatusCode);

            var createdOrg = await client.PostAsJsonAsync("/api/organizations", new CreateOrganizationRequest
            {
                Name = "QA đơn vị email hợp lệ",
                Email = "qa.org@example.com"
            });
            Assert.Equal(HttpStatusCode.OK, createdOrg.StatusCode);
            createdOrgId = (await createdOrg.Content.ReadFromJsonAsync<ApiResponse<OrganizationListDto>>())!.Data!.Id;

            var updateOrg = await client.PutAsJsonAsync($"/api/organizations/{createdOrgId}", new UpdateOrganizationRequest
            {
                Name = "QA đơn vị email hợp lệ",
                Email = invalid
            });
            Assert.Equal(HttpStatusCode.BadRequest, updateOrg.StatusCode);

            var org = await client.GetFromJsonAsync<ApiResponse<OrganizationListDto>>($"/api/organizations/{createdOrgId}");
            Assert.Equal("qa.org@example.com", org!.Data!.Email);
        }
        finally
        {
            if (personId.HasValue)
                await client.DeleteAsync($"/api/personnel/{personId}");
            if (createdOrgId.HasValue)
                await client.DeleteAsync($"/api/organizations/{createdOrgId}");
        }
    }

    private async Task<HttpClient> CreateClientAsync()
    {
        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = "admin",
            Password = "Sample@123"
        });
        var body = await login.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body!.Data!.Token);
        return client;
    }
}
