using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using QLTBYT.API.Helpers;
using QLTBYT.API.Models.DTOs.Device;

namespace QLTBYT.API.Services;

public sealed class PrintSigningSessions : IDisposable
{
    public const int MaxPdfBytes = 4 * 1024 * 1024;
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = 256 * 1024 * 1024 });

    public PrintSigningSession? Create(int userId, int deviceId, string kind, byte[] pdf, SigningAccount account)
    {
        var session = new PrintSigningSession(Guid.NewGuid(), userId, deviceId, kind, pdf, account);
        _cache.Set(session.Id, session, new MemoryCacheEntryOptions
        {
            Size = 2L * pdf.Length + 128 * 1024,
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
        });
        return Get(session.Id, userId, deviceId);
    }

    internal PrintSigningSession? Get(Guid id, int userId, int deviceId) =>
        _cache.TryGetValue<PrintSigningSession>(id, out var session) &&
        session!.UserId == userId && session.DeviceId == deviceId ? session : null;

    public void Dispose() => _cache.Dispose();
}

public sealed record PrintSigningSession(Guid Id, int UserId, int DeviceId, string Kind, byte[] OriginalPdf, SigningAccount Account)
{
    internal SemaphoreSlim Gate { get; } = new(1);
    internal string TransactionId { get; } =
        $"CA2{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}{RandomNumberGenerator.GetInt32(1_000_000):D6}";
    internal string DocumentId => $"DOC_{TransactionId[^12..]}";
    internal PreparedPrint? Prepared { get; set; }
    internal byte[]? Signature { get; set; }
    internal DeviceFileDto? File { get; set; }
    internal string State { get; set; } = "preview";
}
