using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLTBYT.API.Authorization;
using iText.Signatures;
using QLTBYT.API.Helpers;
using QLTBYT.API.Services;

namespace QLTBYT.API.Controllers;

[ApiController]
[Route("api/devices/{deviceId:int}/print-signing")]
[ServiceFilter(typeof(DeviceOrganizationScopeFilter))]
public sealed class PrintSigningController : ControllerBase
{
    private readonly PrintSigningSessions _sessions;
    private readonly IReportService _reports;
    private readonly IDeviceService _devices;
    private readonly ICurrentUserService _user;
    private readonly RemoteSigningClient _remote;
    private readonly IFileStorageService _files;
    private readonly IUserAccountService _accounts;
    private readonly ILogger<PrintSigningController> _logger;

    public PrintSigningController(PrintSigningSessions sessions, IReportService reports, IDeviceService devices,
        ICurrentUserService user, RemoteSigningClient remote, IFileStorageService files,
        IUserAccountService accounts, ILogger<PrintSigningController> logger)
    {
        (_sessions, _reports, _devices, _user, _remote, _logger) =
            (sessions, reports, devices, user, remote, logger);
        _files = files;
        _accounts = accounts;
    }

    private async Task<SigningAccount?> GetSigningAccountAsync(int userId)
    {
        if (!_remote.Enabled) return null;
        var user = await _accounts.GetUserAsync(userId);
        return user is { SigningUserId: { Length: > 0 } signingId, SigningSerialNumber: { Length: > 0 } serial }
            ? new SigningAccount(signingId, serial) : null;
    }

    [HttpPost("preview/{kind}")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.DigitalSigningPreview)]
    public async Task<IActionResult> Preview(int deviceId, string kind)
    {
        if (_user.UserId is not int userId) return Forbid();
        var html = kind switch
        {
            "repair" => await _reports.GetDeviceRepairPrintHtmlAsync(deviceId),
            "handover" => await _reports.GetDeviceHandoverPrintHtmlAsync(deviceId),
            "acceptance" => await _reports.GetDeviceAcceptancePrintHtmlAsync(deviceId),
            _ => null
        };
        if (html is null) return NotFound();

        return await PreviewResult(userId, deviceId, kind, HtmlSlipPdf.Convert(html));
    }

    [HttpPost("preview/files/{fileId:int}")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.DigitalSigningPreview)]
    public async Task<IActionResult> PreviewFile(int deviceId, int fileId, CancellationToken token)
    {
        if (_user.UserId is not int userId) return Forbid();
        var device = await _devices.GetDeviceByIdAsync(deviceId);
        var path = device?.Files.FirstOrDefault(file => file.Id == fileId)?.Path?.Replace('\\', '/');
        if (string.IsNullOrWhiteSpace(path)) return NotFound();
        if (!string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Chỉ hỗ trợ ký tài liệu PDF." });

        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(_files.GetRootPath()));
        var relative = path.StartsWith("FILELUU/", StringComparison.OrdinalIgnoreCase) ? path[8..] : path;
        var fullPath = Path.GetFullPath(relative, root);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar, comparison) || !System.IO.File.Exists(fullPath))
            return NotFound();

        await using var source = System.IO.File.OpenRead(fullPath);
        if (source.Length < 5 || source.Length > PrintSigningSessions.MaxPdfBytes)
            return BadRequest(new { message = "Dung lượng tài liệu PDF không hợp lệ hoặc vượt quá 4 MB." });
        var pdf = new byte[(int)source.Length];
        await source.ReadExactlyAsync(pdf, token);
        if (!pdf.AsSpan(0, 5).SequenceEqual("%PDF-"u8))
            return BadRequest(new { message = "Tệp không có định dạng PDF hợp lệ." });
        return await PreviewResult(userId, deviceId, $"document-{fileId}", pdf, Path.GetFileName(path));
    }

    private async Task<IActionResult> PreviewResult(int userId, int deviceId, string kind, byte[] pdf, string? fileName = null)
    {
        if (pdf.Length > PrintSigningSessions.MaxPdfBytes)
            return BadRequest(new { message = "Phiếu vượt quá dung lượng cho phép của phiên ký." });

        var account = await GetSigningAccountAsync(userId);
        var session = account is null ? null : _sessions.Create(userId, deviceId, kind, pdf, account);
        Response.Headers.CacheControl = "no-store";
        return Ok(new { sessionId = session?.Id, pdfBase64 = Convert.ToBase64String(pdf), fileName });
    }

    [HttpPost("{id:guid}/sign")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.DigitalSigningUse)]
    public async Task<IActionResult> Start(int deviceId, Guid id, SigningRegion region, CancellationToken token)
    {
        if (_user.UserId is not int userId) return Forbid();
        var session = _sessions.Get(id, userId, deviceId);
        if (session is null || await _devices.GetDeviceByIdAsync(deviceId) is null) return NotFound();

        if (await GetSigningAccountAsync(userId) != session.Account) return Forbid();

        await session.Gate.WaitAsync(token);
        var failureMessage = "Không chuẩn bị được yêu cầu ký. Hãy kiểm tra cấu hình CA2 RS.";
        try
        {
            if (session.State != "preview") return SessionResult(session);
            try
            {
                RemoteSignedPdf.ValidateRegion(session.OriginalPdf, region);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }

            failureMessage = "Không lấy được chứng thư từ CA2 RS. Hãy thử lại hoặc báo quản trị viên.";
            var chain = await _remote.GetCertificatesAsync(session.Account, token);
            failureMessage = "Không chuẩn bị được chữ ký trên phiếu PDF.";
            session.Prepared = RemoteSignedPdf.Prepare(session.OriginalPdf, region, chain);
            // The provider may have accepted the request even if the HTTP response is lost.
            // Record pending before submitting and only check status after that point.
            session.State = "pending";
            var result = await _remote.StartAsync(session.Account, session.TransactionId, session.DocumentId, session.Prepared.RemoteDigest, token);
            ApplyRemoteResult(session, result);
            return SessionResult(session);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Cannot start remote print signing for session {SessionId}", id);
            return session.State == "pending" ? SessionResult(session)
                : StatusCode(502, new { message = failureMessage });
        }
        finally { session.Gate.Release(); }
    }

    [HttpPost("{id:guid}/status")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.DigitalSigningUse)]
    public async Task<IActionResult> Status(int deviceId, Guid id, CancellationToken token)
    {
        if (_user.UserId is not int userId) return Forbid();
        var session = _sessions.Get(id, userId, deviceId);
        if (session is null) return NotFound(new { message = "Phiên ký đã hết hạn. Hãy mở lại phiếu." });
        var device = await _devices.GetDeviceByIdAsync(deviceId);
        if (device is null) return NotFound();

        if (await GetSigningAccountAsync(userId) != session.Account) return Forbid();

        await session.Gate.WaitAsync(token);
        try
        {
            if (session.State == "pending")
            {
                var result = await _remote.StatusAsync(session.Account, session.TransactionId, session.DocumentId, token);
                ApplyRemoteResult(session, result);
            }

            if (session.State == "signed")
            {
                var fileName = $"{session.Kind}-{deviceId}-{session.Id:N}-signed.pdf";
                var path = $"FILELUU/{deviceId}/{fileName}";
                var file = device.Files.FirstOrDefault(row => row.Path == path);
                if (file is null)
                {
                    byte[] pdf;
                    try
                    {
                        pdf = RemoteSignedPdf.Complete(session.Prepared!, session.Signature!,
                            new TSAClientBouncyCastle(_remote.TsaUrl));
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Cannot verify or timestamp PDF for session {SessionId}", id);
                        return StatusCode(502, new { message = "Chưa hoàn tất xác minh chữ ký hoặc lấy dấu thời gian. Hãy kiểm tra lại trạng thái." });
                    }

                    using var content = new MemoryStream(pdf);
                    file = await _devices.AddFileAsync(deviceId, content, fileName,
                        $"Phiếu {session.Kind} đã ký số · {User.FindFirstValue(ClaimTypes.Name)} · CA2 RS {session.TransactionId}");
                }
                session.File = file;
                session.State = "completed";
            }

            return SessionResult(session);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Cannot complete remote print signing for session {SessionId}", id);
            return StatusCode(502, new { message = "Chưa kiểm tra được kết quả ký. Hãy thử lại trên phiên này." });
        }
        finally { session.Gate.Release(); }
    }

    private IActionResult SessionResult(PrintSigningSession session) =>
        Ok(new { state = session.State, transactionId = session.TransactionId, file = session.File });

    private static void ApplyRemoteResult(PrintSigningSession session, RemoteSigningResult result)
    {
        session.State = result.State;
        session.Signature = result.Signature;
    }
}
