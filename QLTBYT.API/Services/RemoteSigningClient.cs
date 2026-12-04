using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using QLTBYT.API.Configuration;

namespace QLTBYT.API.Services;

public sealed record SigningAccount(string UserId, string SerialNumber);

public sealed class RemoteSigningClient
{
    private readonly HttpClient _http;
    private readonly RemoteSigningSettings _settings;

    public RemoteSigningClient(HttpClient http, IOptions<RemoteSigningSettings> options)
    {
        _http = http;
        _settings = options.Value;
    }

    public bool Enabled => _settings.Enabled;

    public string TsaUrl => _settings.TsaUrl;

    public async Task<byte[][]> GetCertificatesAsync(SigningAccount account, CancellationToken token)
    {
        if (!Uri.TryCreate(TsaUrl, UriKind.Absolute, out var tsa) || tsa.Scheme is not ("https" or "http"))
            throw new InvalidOperationException("Chưa cấu hình máy chủ dấu thời gian.");
        var response = await PostAsync(account, "/rssp/v2/neac/get_certificate", new()
        {
            ["serial_number"] = NormalizeSerial(account.SerialNumber),
            ["transaction_id"] = ""
        }, token);
        if (Code(response) == 200 && response.TryGetProperty("data", out var data) &&
            data.TryGetProperty("user_certificates", out var certs) && certs.ValueKind == JsonValueKind.Array)
        {
            foreach (var cert in certs.EnumerateArray())
            {
                if (NormalizeSerial(Text(cert, "serial_number")) != NormalizeSerial(account.SerialNumber))
                    continue;
                if (Text(cert, "cert_data") is not { Length: > 0 } leaf) break;
                cert.TryGetProperty("chain_data", out var chain);
                return new[] { leaf, Text(chain, "ca_cert"), Text(chain, "root_cert") }
                    .Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => Convert.FromBase64String(value!)).ToArray();
            }
        }
        throw new InvalidOperationException("CA2 RS không trả chứng thư khớp với cấu hình ký.");
    }

    public async Task<RemoteSigningResult> StartAsync(SigningAccount account, string transaction, string document, byte[] digest, CancellationToken token)
    {
        var result = await PostAsync(account, "/api/data/sign", new()
        {
            ["serial_number"] = NormalizeSerial(account.SerialNumber),
            ["transaction_id"] = transaction,
            ["time_stamp"] = "",
            ["urlWebhook"] = "",
            ["sign_files"] = new[] { new { data_to_be_signed = Convert.ToBase64String(digest),
                doc_id = document, file_type = "pdf", sign_type = "hash" } }
        }, token);
        return ReadResult(result, transaction, document);
    }

    public async Task<RemoteSigningResult> StatusAsync(SigningAccount account, string transaction, string document, CancellationToken token)
    {
        var result = await PostAsync(account, "/api/data/status", new() { ["transaction_id"] = transaction }, token);
        return ReadResult(result, transaction, document);
    }

    private async Task<JsonElement> PostAsync(SigningAccount account, string path, Dictionary<string, object?> payload, CancellationToken token)
    {
        if (!Uri.TryCreate(_settings.BaseUrl, UriKind.Absolute, out var origin) || origin.Scheme != Uri.UriSchemeHttps ||
            string.IsNullOrWhiteSpace(_settings.SpId) || string.IsNullOrWhiteSpace(_settings.SpPassword) ||
            string.IsNullOrWhiteSpace(account.UserId) || string.IsNullOrWhiteSpace(account.SerialNumber))
            throw new InvalidOperationException("Cấu hình CA2 RS trên máy chủ chưa đầy đủ.");

        payload["sp_id"] = _settings.SpId;
        payload["sp_password"] = _settings.SpPassword;
        payload["user_id"] = account.UserId;
        // CA2 RS requires Content-Length and returns HTTP 500 for a chunked JSON body.
        using var content = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(payload));
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        using var response = await _http.PostAsync(new Uri(origin, path), content, token);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: token);
        if (!response.IsSuccessStatusCode && Code(body) == 0)
            throw new HttpRequestException($"CA2 RS returned HTTP {(int)response.StatusCode} for {path}.");
        return body;
    }

    internal static RemoteSigningResult ReadResult(JsonElement body, string transaction, string document)
    {
        if (body.ValueKind == JsonValueKind.Object &&
            body.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
        {
            if (Text(data, "transaction_id") is { } returned && returned != transaction)
                throw new InvalidOperationException("CA2 RS trả mã giao dịch không khớp.");
            foreach (var key in new[] { "signatures", "sign_files" })
            {
                if (!data.TryGetProperty(key, out var files) || files.ValueKind != JsonValueKind.Array) continue;
                foreach (var file in files.EnumerateArray())
                    if (Text(data, "transaction_id") == transaction && Text(file, "doc_id") == document &&
                        Text(file, "signature_value") is { Length: > 0 } signature)
                        return new("signed", Convert.FromBase64String(signature));
            }
        }

        var message = Text(body, "message") ?? "";
        if (message.Contains("từ chối", StringComparison.OrdinalIgnoreCase) || message.Contains("reject", StringComparison.OrdinalIgnoreCase))
            return new("rejected");
        if (message.Contains("hết hạn", StringComparison.OrdinalIgnoreCase) || message.Contains("expired", StringComparison.OrdinalIgnoreCase))
            return new("expired");
        return new(Code(body) is 200 or 102 or 1001 or 1002 ? "pending" : "failed");
    }

    private static int Code(JsonElement body) => int.TryParse(Text(body, "status_code"), out var value) ? value : 0;
    private static string NormalizeSerial(string? value) =>
        new string((value ?? "").Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();

    private static string? Text(JsonElement element, string key) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(key, out var value) &&
        value.ValueKind is JsonValueKind.String or JsonValueKind.Number ? value.ToString() : null;
}

public sealed record RemoteSigningResult(string State, byte[]? Signature = null);
