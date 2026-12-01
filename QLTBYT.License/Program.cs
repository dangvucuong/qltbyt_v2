using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

if (args is ["generate-keys", var directory])
{
    Directory.CreateDirectory(directory);
    using var key = RSA.Create(3072);
    using (var writer = new StreamWriter(new FileStream(Path.Combine(directory, "private.pem"), FileMode.CreateNew)))
        writer.Write(key.ExportPkcs8PrivateKeyPem());
    using (var writer = new StreamWriter(new FileStream(Path.Combine(directory, "public.pem"), FileMode.CreateNew)))
        writer.Write(key.ExportSubjectPublicKeyInfoPem());
    return;
}

var builder = WebApplication.CreateBuilder(args);
string Required(string name) => builder.Configuration[name] is { Length: > 0 } value
    ? value : throw new InvalidOperationException($"Missing {name}");

var adminKey = Required("License:AdminKey");
if (adminKey.Length < 32)
    throw new InvalidOperationException("License:AdminKey must have at least 32 characters.");
var adminHash = SHA256.HashData(Encoding.UTF8.GetBytes(adminKey));
var keyId = Required("License:KeyId");
using var signingKey = RSA.Create();
signingKey.ImportFromPem(File.ReadAllText(Required("License:PrivateKeyPath")));
if (signingKey.KeySize < 2048 || signingKey.ExportParameters(true).D is null)
    throw new InvalidOperationException("An RSA private key of at least 2048 bits is required.");

var statePath = Path.GetFullPath(Required("License:StatePath"));
Directory.CreateDirectory(Path.GetDirectoryName(statePath)!);
using var stateLock = new FileStream(statePath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
var state = File.Exists(statePath)
    ? JsonSerializer.Deserialize<Dictionary<Guid, Installation>>(File.ReadAllText(statePath))
        ?? throw new InvalidDataException("License state is empty.")
    : new Dictionary<Guid, Installation>();
var gate = new object();
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
var header = Encode(new { alg = "RS256", kid = keyId, typ = "qltbyt-license+jwt" });
const string adminScheme = "LicenseAdmin";
var localAdminEnabled = builder.Configuration.GetValue<bool>("License:EnableLocalAdmin");
var sessionId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
if (localAdminEnabled)
{
    builder.Services.AddAuthentication().AddCookie(adminScheme, options =>
    {
        options.Cookie.Name = "__Host-QLTBYTLicenseAdmin";
        options.Cookie.Path = "/";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = false;
    });
}
var app = builder.Build();

bool IsLocalAdmin(HttpContext context) => localAdminEnabled && context.Request.IsHttps &&
    context.Request.Host.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) &&
    context.Connection.RemoteIpAddress is { } ip && System.Net.IPAddress.IsLoopback(ip);

bool ValidAdminKey(string value) =>
    CryptographicOperations.FixedTimeEquals(adminHash, SHA256.HashData(Encoding.UTF8.GetBytes(value)));

if (localAdminEnabled)
{
    app.MapGet("/admin", (HttpContext context) =>
    {
        if (!IsLocalAdmin(context)) return Results.NotFound();
        var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers.ContentSecurityPolicy =
            $"default-src 'none'; script-src 'nonce-{nonce}'; style-src 'nonce-{nonce}'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
        using var stream = typeof(AdminLogin).Assembly.GetManifestResourceStream("QLTBYT.License.Admin.html")!;
        using var reader = new StreamReader(stream);
        return Results.Content(reader.ReadToEnd().Replace("__NONCE__", nonce), "text/html; charset=utf-8");
    });

    app.MapPost("/admin/login", async (HttpContext context, AdminLogin input) =>
    {
        if (!IsLocalAdmin(context)) return Results.NotFound();
        if (context.Request.Headers["X-License-Admin"] != "1") return Results.StatusCode(403);
        if (input.Key is null || !ValidAdminKey(input.Key)) return Results.Unauthorized();
        context.Response.Headers.CacheControl = "no-store";
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, sessionId) }, adminScheme);
        await context.SignInAsync(adminScheme, new ClaimsPrincipal(identity));
        return Results.NoContent();
    });

    app.MapPost("/admin/logout", async (HttpContext context) =>
    {
        if (!IsLocalAdmin(context)) return Results.NotFound();
        if (context.Request.Headers["X-License-Admin"] != "1") return Results.StatusCode(403);
        await context.SignOutAsync(adminScheme);
        return Results.NoContent();
    });
}

string Encode<T>(T value) => WebEncoders.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(value, json));

void Save(Guid id, Installation entry)
{
    var updated = new Dictionary<Guid, Installation>(state) { [id] = entry };
    var temp = statePath + ".tmp";
    using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
    {
        JsonSerializer.Serialize(stream, updated);
        stream.Flush(flushToDisk: true);
    }
    File.Move(temp, statePath, overwrite: true);
    state = updated;
}

app.MapPost("/api/licenses/check", (CheckRequest request, HttpContext context) =>
{
    if (request.InstallationId == Guid.Empty)
        return Results.BadRequest();

    context.Response.Headers.CacheControl = "no-store";
    lock (gate)
    {
        var now = DateTimeOffset.UtcNow;
        var known = state.TryGetValue(request.InstallationId, out var entry);
        entry ??= new Installation("pending", null, 0, null);
        var status = entry.StatusAt(now);
        DateTimeOffset? offlineUntil = status == "active"
            ? (entry.ExpiresAtUtc < now.AddHours(72) ? entry.ExpiresAtUtc : now.AddHours(72))
            : null;
        var payload = Encode(new
        {
            version = 1,
            issuer = "qltbyt-license",
            audience = "qltbyt-hospital-api",
            installationId = request.InstallationId,
            status,
            stateVersion = entry.StateVersion,
            issuedAtUtc = now.UtcDateTime,
            licenseExpiresAtUtc = entry.ExpiresAtUtc?.UtcDateTime,
            offlineUntilUtc = offlineUntil?.UtcDateTime
        });
        var input = $"{header}.{payload}";
        var signature = signingKey.SignData(Encoding.ASCII.GetBytes(input), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        if (known)
            Save(request.InstallationId, entry with { LastCheckAtUtc = now });
        return Results.Ok(new { ticket = $"{input}.{WebEncoders.Base64UrlEncode(signature)}" });
    }
});

var admin = app.MapGroup("/api/admin/licenses");
admin.AddEndpointFilter(async (context, next) =>
{
    var authorization = context.HttpContext.Request.Headers.Authorization.ToString();
    var allowed = authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) && ValidAdminKey(authorization[7..]);
    if (!allowed && IsLocalAdmin(context.HttpContext) && context.HttpContext.Request.Headers["X-License-Admin"] == "1")
    {
        var session = await context.HttpContext.AuthenticateAsync(adminScheme);
        allowed = session.Succeeded && session.Principal?.FindFirstValue(ClaimTypes.NameIdentifier) == sessionId;
    }
    if (!allowed) return Results.Unauthorized();
    context.HttpContext.Response.Headers.CacheControl = "no-store";
    return await next(context);
});

admin.MapGet("", () =>
{
    lock (gate)
    {
        var now = DateTimeOffset.UtcNow;
        return Results.Ok(state.Select(pair => new
        {
            InstallationId = pair.Key,
            pair.Value.HospitalName,
            pair.Value.HospitalCode,
            pair.Value.LicenseType,
            status = pair.Value.StatusAt(now),
            pair.Value.IssuedAtUtc,
            pair.Value.ExpiresAtUtc,
            pair.Value.LastCheckAtUtc
        }).OrderBy(entry => entry.HospitalName).ThenBy(entry => entry.InstallationId).ToArray());
    }
});

admin.MapGet("/{installationId:guid}", (Guid installationId) =>
{
    lock (gate)
        return state.TryGetValue(installationId, out var entry)
            ? Results.Ok(entry with { Status = entry.StatusAt(DateTimeOffset.UtcNow) })
            : Results.NotFound();
});

admin.MapPut("/{installationId:guid}/profile", (Guid installationId, HospitalProfile request) =>
{
    var name = request.HospitalName?.Trim();
    var code = request.HospitalCode?.Trim();
    if (installationId == Guid.Empty || name is not { Length: > 0 and <= 200 } ||
        code is not { Length: > 0 and <= 50 })
        return Results.BadRequest(new { error = "Cần tên bệnh viện (tối đa 200 ký tự) và mã bệnh viện (tối đa 50 ký tự)." });

    lock (gate)
    {
        var now = DateTimeOffset.UtcNow;
        var current = state.GetValueOrDefault(installationId) ?? new Installation("pending", null, 0, null);
        var next = current with { HospitalName = name, HospitalCode = code };
        if (next != current)
        {
            next = next.Record("profile", now);
            Save(installationId, next);
        }
        return Results.Ok(next with { Status = next.StatusAt(now) });
    }
});

admin.MapPost("/{installationId:guid}/{action}", (Guid installationId, string action, ChangeRequest? request) =>
{
    if (installationId == Guid.Empty)
        return Results.BadRequest();

    lock (gate)
    {
        var current = state.GetValueOrDefault(installationId) ?? new Installation("pending", null, 0, null);
        var now = DateTimeOffset.UtcNow;
        DateTimeOffset? expiration;
        string status;
        var licenseType = current.LicenseType;
        var issuedAt = current.IssuedAtUtc;
        switch (action)
        {
            case "trial" when current.Status == "pending":
                status = "active";
                expiration = now.AddMonths(6);
                licenseType = "trial";
                issuedAt = now;
                break;
            case "trial":
                return Results.Conflict();
            case "issue" when current.Status == "pending":
            case "convert" when current.Status != "pending" && current.LicenseType != "official":
            case "renew" when current.Status != "pending":
                expiration = request?.ExpiresAtUtc?.ToUniversalTime();
                if (expiration is null || expiration <= now)
                    return Results.BadRequest(new { error = "Hạn sử dụng phải là thời điểm trong tương lai." });
                status = "active";
                if (action != "renew")
                {
                    licenseType = "official";
                    issuedAt = now;
                }
                break;
            case "revoke" when current.Status != "pending":
                status = "revoked";
                expiration = current.ExpiresAtUtc;
                break;
            case "issue":
            case "convert":
                return Results.Conflict();
            default:
                return Results.NotFound();
        }

        var next = (current with
        {
            Status = status,
            ExpiresAtUtc = expiration,
            StateVersion = checked(current.StateVersion + 1),
            LicenseType = licenseType,
            IssuedAtUtc = issuedAt
        }).Record(action == "renew" && current.Status == "revoked" ? "reopen" : action, now);
        Save(installationId, next);
        return Results.Ok(next);
    }
});

app.Run();

record CheckRequest(Guid InstallationId);
record AdminLogin(string? Key);
record ChangeRequest(DateTimeOffset? ExpiresAtUtc);
record HospitalProfile(string? HospitalName, string? HospitalCode);
record LicenseChange(string Action, DateTimeOffset AtUtc, string Status, DateTimeOffset? ExpiresAtUtc,
    string? LicenseType, long StateVersion, string? HospitalName, string? HospitalCode);
record Installation(string Status, DateTimeOffset? ExpiresAtUtc, long StateVersion, DateTimeOffset? LastCheckAtUtc,
    string? HospitalName = null, string? HospitalCode = null, string? LicenseType = null,
    DateTimeOffset? IssuedAtUtc = null, LicenseChange[]? History = null)
{
    public string StatusAt(DateTimeOffset now) => Status == "active" && ExpiresAtUtc <= now ? "expired" : Status;

    public Installation Record(string action, DateTimeOffset now) => this with
    {
        History = [.. History ?? [], new(action, now, StatusAt(now), ExpiresAtUtc, LicenseType,
            StateVersion, HospitalName, HospitalCode)]
    };
}
