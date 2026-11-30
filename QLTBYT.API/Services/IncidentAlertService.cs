using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using QLTBYT.API.Data;

namespace QLTBYT.API.Services;

public interface IIncidentAlertService
{
    Task SendIncidentCreatedAsync(int deviceId, string content);
    Task SendIncidentResolvedAsync(int deviceId, string content);
}

public class IncidentAlertService : IIncidentAlertService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IEmailNotificationService _email;
    private readonly IFirebasePushService _firebase;
    private readonly ILogger<IncidentAlertService> _logger;

    public IncidentAlertService(
        AppDbContext context,
        ICurrentUserService currentUser,
        IEmailNotificationService email,
        IFirebasePushService firebase,
        ILogger<IncidentAlertService> logger)
    {
        _context = context;
        _currentUser = currentUser;
        _email = email;
        _firebase = firebase;
        _logger = logger;
    }

    public Task SendIncidentCreatedAsync(int deviceId, string content) =>
        NotifyAsync(deviceId, content, "Thông báo sự cố thiết bị", "Yêu cầu thiết bị mới");

    public Task SendIncidentResolvedAsync(int deviceId, string content) =>
        NotifyAsync(deviceId, content, "Xử lý tình trạng thiết bị", "Sự cố đã xử lý");

    private async Task NotifyAsync(int deviceId, string content, string emailSubject, string pushTitle)
    {
        try
        {
            var device = await _context.Devices.AsNoTracking()
                .Include(d => d.Organization)
                .FirstOrDefaultAsync(d => d.Id == deviceId);
            if (device is null)
            {
                _logger.LogWarning("Bỏ qua email sự cố vì không thấy thiết bị {DeviceId}", deviceId);
                return;
            }

            var actor = await ActorNameAsync();
            var when = DateTime.Now.ToString("HH:mm:ss dd-MM-yyyy");
            var deviceName = string.IsNullOrWhiteSpace(device.Name) ? device.DeviceCode ?? deviceId.ToString() : device.Name;
            var body = BuildBody(deviceName, content, device.Serial, device.Organization?.Name, actor, when);
            var pushBody = $"{deviceName}: {content}";

            var managerId = device.ManagerUserId;
            var people = await _context.UserAccounts.AsNoTracking()
                .Where(u => (u.AccountType != null && u.AccountType < 3)
                    || (managerId != null && u.Id == managerId))
                .ToListAsync();

            var sentEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var user in people)
            {
                var address = user.Email?.Trim();
                if (!string.IsNullOrWhiteSpace(address) && sentEmails.Add(address))
                {
                    await _email.SendAsync(address, emailSubject, body, isHtml: true);
                }

                if (!string.IsNullOrWhiteSpace(user.RegId))
                {
                    await _firebase.SendToDeviceAsync(user.RegId, pushTitle, pushBody);
                }
            }

            _logger.LogDebug(
                "Đã xét {Count} tài khoản cho email sự cố thiết bị {DeviceId}, gửi {Emails} địa chỉ có email",
                people.Count,
                deviceId,
                sentEmails.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gửi thông báo sự cố thiết bị {DeviceId} thất bại", deviceId);
        }
    }

    private async Task<string> ActorNameAsync()
    {
        if (!_currentUser.UserId.HasValue) return string.Empty;
        var user = await _context.UserAccounts.AsNoTracking()
            .Where(u => u.Id == _currentUser.UserId.Value)
            .Select(u => new { u.FullName, u.Username })
            .FirstOrDefaultAsync();
        if (user is null) return string.Empty;
        return string.IsNullOrWhiteSpace(user.FullName) ? user.Username ?? string.Empty : user.FullName;
    }

    private static string BuildBody(
        string? deviceName,
        string? content,
        string? serial,
        string? department,
        string actor,
        string when)
    {
        return "Thiết bị: " + Html(deviceName)
            + "<br/>Nội dung: " + Html(content)
            + "<br/>Serial: " + Html(serial)
            + "<br/>Thuộc đơn vị: " + Html(department)
            + "<br/>Người thực hiện: " + Html(actor)
            + "<br/>Ngày thực hiện: " + Html(when);
    }

    private static string Html(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
