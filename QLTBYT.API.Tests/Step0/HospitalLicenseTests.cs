using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using QLTBYT.API.Services;

namespace QLTBYT.API.Tests.Step0;

public class HospitalLicenseTests
{
    [Fact]
    public void Validates_signature_installation_and_exact_deadlines()
    {
        using var key = RSA.Create(2048);
        using var otherKey = RSA.Create(2048);
        var id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var compact = Sign(key, id, "active", 1, now);
        var ticket = LicenseTicket.Verify(compact, id, "test", key);
        Assert.Equal("active", ticket.StatusAt(now.AddHours(72).AddTicks(-1)));
        Assert.Equal("unverified", ticket.StatusAt(now.AddHours(72)));
        Assert.Equal("expired", ticket.StatusAt(now.AddDays(5)));
        Assert.Throws<InvalidDataException>(() => LicenseTicket.Verify(compact, id, "test", otherKey));
        Assert.Throws<InvalidDataException>(() => LicenseTicket.Verify(compact, Guid.NewGuid(), "test", key));
        var revoked = LicenseTicket.Verify(Sign(key, id, "revoked", 2, now), id, "test", key);
        Assert.True(ticket.IsOlderThan(revoked));
    }

    [Fact]
    public async Task Production_gates_login_and_files_and_preserves_verified_state_across_restarts()
    {
        using var key = RSA.Create(2048);
        var id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var dir = Directory.CreateTempSubdirectory("qltbyt-license-test-");
        var publicKey = Path.Combine(dir.FullName, "public.pem");
        var cache = Path.Combine(dir.FullName, "ticket.json");
        File.WriteAllText(publicKey, key.ExportSubjectPublicKeyInfoPem());
        try
        {
            await CheckAsync(Sign(key, id, "pending", 0, now), "pending");
            var active = Sign(key, id, "active", 1, now);
            await CheckAsync(active, "active");
            await CheckAsync(null, "active");
            await CheckAsync(Sign(key, id, "revoked", 2, now), "revoked");
            await CheckAsync(active, "revoked");
            await CheckAsync(null, "revoked");
        }
        finally
        {
            File.Delete(cache);
            File.Delete(publicKey);
            dir.Delete();
        }

        async Task CheckAsync(string? reply, string expected)
        {
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.UseSetting("ConnectionStrings:DefaultConnection",
                    "Server=tcp:127.0.0.1,1;Database=Unused;Connect Timeout=1;ConnectRetryCount=0;Integrated Security=true");
                builder.UseSetting("HospitalLicense:InstallationId", id.ToString());
                builder.UseSetting("HospitalLicense:CheckUrl", "https://licenses.test/api/licenses/check");
                builder.UseSetting("HospitalLicense:PublicKeyPath", publicKey);
                builder.UseSetting("HospitalLicense:CachePath", cache);
                builder.UseSetting("HospitalLicense:KeyId", "test");
                builder.ConfigureServices(services => services.AddHttpClient(nameof(HospitalLicense))
                    .ConfigurePrimaryHttpMessageHandler(() => new LicenseHandler(reply)));
            });
            using var client = factory.CreateClient();
            var status = await client.GetFromJsonAsync<JsonElement>("/api/license/status");
            Assert.Equal(expected, status.GetProperty("status").GetString());
            Assert.Equal(id, status.GetProperty("installationId").GetGuid());
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/health/ping")).StatusCode);
            var files = await client.GetAsync("/files/nonexistent-license-test");
            Assert.Equal(expected == "active" ? HttpStatusCode.NotFound : HttpStatusCode.ServiceUnavailable, files.StatusCode);
            using var login = await client.PostAsJsonAsync("/api/auth/login", new { });
            Assert.Equal(expected == "active" ? HttpStatusCode.BadRequest : HttpStatusCode.ServiceUnavailable, login.StatusCode);
        }
    }

    private static string Sign(RSA key, Guid id, string status, long stateVersion, DateTimeOffset issuedAtUtc)
    {
        var header = Encode(new { alg = "RS256", kid = "test", typ = "qltbyt-license+jwt" });
        var payload = Encode(new
        {
            version = 1, issuer = "qltbyt-license", audience = "qltbyt-hospital-api", installationId = id,
            status, stateVersion, issuedAtUtc, licenseExpiresAtUtc = issuedAtUtc.AddDays(5),
            offlineUntilUtc = status == "active" ? issuedAtUtc.AddHours(72) : (DateTimeOffset?)null
        });
        var input = header + "." + payload;
        var signature = key.SignData(Encoding.ASCII.GetBytes(input), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return input + "." + WebEncoders.Base64UrlEncode(signature);

        static string Encode<T>(T value) => WebEncoders.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(value));
    }

    private sealed class LicenseHandler : HttpMessageHandler
    {
        private readonly string? _reply;

        public LicenseHandler(string? reply) => _reply = reply;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("https://licenses.test/api/licenses/check", request.RequestUri!.AbsoluteUri);
            Assert.Equal(HttpMethod.Post, request.Method);
            return Task.FromResult(_reply is null
                ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { ticket = _reply }) });
        }
    }
}
