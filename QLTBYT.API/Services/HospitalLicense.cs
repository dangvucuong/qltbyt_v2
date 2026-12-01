using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace QLTBYT.API.Services;

public sealed record LicenseTicket(int Version, string Issuer, string Audience, Guid InstallationId,
    string Status, long StateVersion, DateTimeOffset IssuedAtUtc, DateTimeOffset? LicenseExpiresAtUtc,
    DateTimeOffset? OfflineUntilUtc)
{
    public static LicenseTicket Verify(string compact, Guid installationId, string keyId, RSA key)
    {
        var parts = compact.Split('.');
        if (parts.Length != 3 || parts.Any(p => p.Length == 0 ||
            p.Any(c => !(c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_'))))
            throw new InvalidDataException("Invalid JWS format.");

        using var header = JsonDocument.Parse(WebEncoders.Base64UrlDecode(parts[0]));
        if (header.RootElement.ValueKind != JsonValueKind.Object ||
            header.RootElement.GetProperty("alg").GetString() != "RS256" ||
            header.RootElement.GetProperty("typ").GetString() != "qltbyt-license+jwt" ||
            header.RootElement.GetProperty("kid").GetString() != keyId ||
            header.RootElement.TryGetProperty("crit", out _) || header.RootElement.TryGetProperty("b64", out _) ||
            !key.VerifyData(Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]),
                WebEncoders.Base64UrlDecode(parts[2]), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
            throw new InvalidDataException("Invalid license signature or header.");

        using var payload = JsonDocument.Parse(WebEncoders.Base64UrlDecode(parts[1]));
        if (!payload.RootElement.TryGetProperty("stateVersion", out _))
            throw new InvalidDataException("Missing license state version.");
        var ticket = payload.RootElement.Deserialize<LicenseTicket>(new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (ticket is null || ticket.Version != 1 || ticket.Issuer != "qltbyt-license" ||
            ticket.Audience != "qltbyt-hospital-api" || ticket.InstallationId != installationId ||
            ticket.StateVersion < 0 || ticket.IssuedAtUtc == default ||
            ticket.Status is not ("active" or "pending" or "expired" or "revoked"))
            throw new InvalidDataException("Invalid license claims.");

        if (ticket.Status == "active")
        {
            if (ticket.LicenseExpiresAtUtc is not { } expires || expires <= ticket.IssuedAtUtc ||
                ticket.OfflineUntilUtc is not { } offline || offline != Min(expires, ticket.IssuedAtUtc.AddHours(72)))
                throw new InvalidDataException("Invalid license validity window.");
        }
        else if (ticket.OfflineUntilUtc is not null)
            throw new InvalidDataException("Inactive license has an offline window.");

        return ticket;
    }

    public string StatusAt(DateTimeOffset now)
    {
        if (Status != "active") return Status;
        if (now >= LicenseExpiresAtUtc) return "expired";
        return now >= IssuedAtUtc && now < OfflineUntilUtc ? "active" : "unverified";
    }

    public bool IsOlderThan(LicenseTicket other) => StateVersion < other.StateVersion ||
        (StateVersion == other.StateVersion && IssuedAtUtc < other.IssuedAtUtc);

    private static DateTimeOffset Min(DateTimeOffset a, DateTimeOffset b) => a <= b ? a : b;
}

public sealed class HospitalLicense : BackgroundService
{
    private readonly ILogger<HospitalLicense> _logger;
    private readonly HttpClient _http;
    private readonly string _cachePath;
    private readonly string _keyId;
    private readonly RSA _key = RSA.Create();
    private readonly Uri _checkUri;
    private Snapshot? _current;

    public Guid InstallationId { get; }

    public HospitalLicense(IConfiguration configuration, IHttpClientFactory clients, ILogger<HospitalLicense> logger)
    {
        _logger = logger;
        _http = clients.CreateClient(nameof(HospitalLicense));
        var settings = configuration.GetSection("HospitalLicense");
        if (!Guid.TryParse(settings["InstallationId"], out var id) || id == Guid.Empty)
            throw new InvalidOperationException("HospitalLicense:InstallationId must be a non-empty UUID.");
        if (!Uri.TryCreate(settings["CheckUrl"], UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length != 0)
            throw new InvalidOperationException("HospitalLicense:CheckUrl must be an HTTPS URL.");

        InstallationId = id;
        _checkUri = uri;
        _keyId = Required("KeyId");
        _cachePath = Path.GetFullPath(Required("CachePath"));
        _key.ImportFromPem(File.ReadAllText(Required("PublicKeyPath")));
        if (_key.KeySize < 2048)
            throw new InvalidOperationException("Hospital license public key must be at least 2048 bits.");
        Directory.CreateDirectory(Path.GetDirectoryName(_cachePath)!);

        string Required(string key) => settings[key] is { Length: > 0 } value
            ? value : throw new InvalidOperationException($"Missing HospitalLicense:{key}.");
    }

    public string GetStatus()
    {
        var snapshot = Volatile.Read(ref _current);
        return snapshot is null || !snapshot.TimeIsTrusted ? "unverified" : snapshot.Ticket.StatusAt(snapshot.Now);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            if (File.Exists(_cachePath))
            {
                var cached = JsonSerializer.Deserialize<CachedTicket>(File.ReadAllText(_cachePath))
                    ?? throw new InvalidDataException("License cache is empty.");
                var ticket = LicenseTicket.Verify(cached.Compact, InstallationId, _keyId, _key);
                var wall = DateTimeOffset.UtcNow;
                var trusted = wall >= cached.ObservedAtUtc && cached.EffectiveAtUtc >= ticket.IssuedAtUtc;
                var effective = cached.EffectiveAtUtc + (trusted ? wall - cached.ObservedAtUtc : TimeSpan.Zero);
                Volatile.Write(ref _current, new Snapshot(ticket, cached.Compact, effective,
                    cached.ObservedAtUtc, Stopwatch.GetTimestamp(), trusted));
            }
        }
        catch (Exception ex) when (IsInvalidResponse(ex))
        {
            _logger.LogWarning("Ignoring unreadable or invalid hospital license cache ({ErrorType}).", ex.GetType().Name);
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(30));
        do
        {
            await RefreshAsync(stoppingToken);
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _http.PostAsJsonAsync(_checkUri, new { installationId = InstallationId }, cancellationToken);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<TicketResponse>(cancellationToken: cancellationToken);
            if (string.IsNullOrEmpty(result?.Ticket))
                throw new InvalidDataException("License response does not contain a ticket.");
            var ticket = LicenseTicket.Verify(result.Ticket, InstallationId, _keyId, _key);
            var previous = Volatile.Read(ref _current);
            if (previous is not null && ticket.IsOlderThan(previous.Ticket))
                throw new InvalidDataException("License response is older than the saved ticket.");
            var effective = previous is { TimeIsTrusted: true } && previous.Now > ticket.IssuedAtUtc
                ? previous.Now : ticket.IssuedAtUtc;
            var updated = new Snapshot(ticket, result.Ticket, effective, DateTimeOffset.UtcNow, Stopwatch.GetTimestamp(), true);
            Volatile.Write(ref _current, updated);
            Persist(updated, replacePrevious: true);
            return;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested &&
            (IsInvalidResponse(ex) || ex is HttpRequestException or OperationCanceledException))
        {
            _logger.LogWarning("Hospital license check failed ({ErrorType}). Keeping the last verified state.", ex.GetType().Name);
        }

        if (Volatile.Read(ref _current) is { TimeIsTrusted: true } snapshot)
            Persist(snapshot, replacePrevious: false);
    }

    private void Persist(Snapshot snapshot, bool replacePrevious)
    {
        var temp = _cachePath + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var wall = DateTimeOffset.UtcNow;
                var checkpoint = wall >= snapshot.WallAnchorUtc ? wall : snapshot.WallAnchorUtc;
                JsonSerializer.Serialize(stream, new CachedTicket(snapshot.Compact, checkpoint, snapshot.Now));
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, _cachePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Could not persist the hospital license cache.");
            if (!replacePrevious) return;
            try { File.Delete(_cachePath); }
            catch (Exception deleteError) when (deleteError is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(deleteError, "Could not invalidate the previous hospital license cache.");
            }
        }
    }

    private static bool IsInvalidResponse(Exception ex) => ex is IOException or InvalidDataException or JsonException or
        FormatException or CryptographicException or ArgumentException or InvalidOperationException or
        KeyNotFoundException or UnauthorizedAccessException or OverflowException;

    private sealed record TicketResponse(string Ticket);
    private sealed record CachedTicket(string Compact, DateTimeOffset ObservedAtUtc, DateTimeOffset EffectiveAtUtc);
    private sealed record Snapshot(LicenseTicket Ticket, string Compact, DateTimeOffset EffectiveAtUtc, DateTimeOffset WallAnchorUtc,
        long StartedAt, bool TimeIsTrusted)
    {
        public DateTimeOffset Now => EffectiveAtUtc + Stopwatch.GetElapsedTime(StartedAt);
    }
}
