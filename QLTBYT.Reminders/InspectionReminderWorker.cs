using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using QLTBYT.API.Configuration;
using QLTBYT.API.Data;
using QLTBYT.API.Helpers;
using QLTBYT.API.Models.Domain;
using QLTBYT.API.Services;

namespace QLTBYT.Reminders;

internal sealed class InspectionReminderWorker : BackgroundService
{
    private readonly IServiceScopeFactory scopes;
    private readonly IConfiguration configuration;
    private readonly IOptions<SmtpSettings> smtp;
    private readonly MailKitEmailNotificationService email;
    private readonly IHostApplicationLifetime lifetime;
    private readonly ILogger<InspectionReminderWorker> logger;

    public InspectionReminderWorker(
        IServiceScopeFactory scopes,
        IConfiguration configuration,
        IOptions<SmtpSettings> smtp,
        MailKitEmailNotificationService email,
        IHostApplicationLifetime lifetime,
        ILogger<InspectionReminderWorker> logger)
    {
        this.scopes = scopes;
        this.configuration = configuration;
        this.smtp = smtp;
        this.email = email;
        this.lifetime = lifetime;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var dryRun = configuration.GetValue("InspectionReminders:DryRun", true);
        var runOnce = configuration.GetValue("InspectionReminders:RunOnce", false);
        if (!dryRun && (!smtp.Value.Enabled || string.IsNullOrWhiteSpace(smtp.Value.Host)))
            throw new InvalidOperationException("Enable and configure SMTP before activating reminder delivery.");

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
        while (!stoppingToken.IsCancellationRequested)
        {
            var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);
            var today = localNow.Date;
            var scheduledDay = localNow.Hour < 6 ? today.AddDays(-1) : today;
            var nextRun = scheduledDay.AddDays(1).AddHours(6);
            bool retry;
            try
            {
                retry = await CheckAsync(today, scheduledDay, dryRun, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Inspection reminder check failed");
                if (runOnce) Environment.ExitCode = 1;
                retry = true;
            }

            if (runOnce)
            {
                lifetime.StopApplication();
                return;
            }

            var delay = TimeZoneInfo.ConvertTimeToUtc(nextRun, timeZone) - DateTime.UtcNow;
            if (retry && delay > TimeSpan.FromMinutes(15)) delay = TimeSpan.FromMinutes(15);
            if (delay > TimeSpan.Zero) await Task.Delay(delay, stoppingToken);
        }
    }

    private async Task<bool> CheckAsync(DateTime today, DateTime scheduledDay, bool dryRun, CancellationToken token)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var accounts = await db.UserAccounts.AsNoTracking()
            .Where(u => u.Email != null && (u.Admin == 1 || u.AccountType == 0 || u.AccountType == 1))
            .Select(u => new UserAccount { Id = u.Id, Email = u.Email, Admin = u.Admin,
                AccountType = u.AccountType, OrganizationIds = u.OrganizationIds })
            .ToListAsync(token);
        var recipients = accounts
            .Where(u => MailboxAddress.TryParse(u.Email?.Trim(), out _))
            .Select(u => new
            {
                u.Id, Email = u.Email!.Trim(), Admin = RoleMapper.IsAdminTier(u),
                Organizations = OrganizationScopeHelper.ParseOrganizationIds(u.OrganizationIds)
            }).ToArray();

        var retry = false;
        var candidateCount = 0;
        var sentCount = 0;
        var cursor = 0;
        while (true)
        {
            var devices = await db.Devices.AsNoTracking()
                .Where(d => d.Id > cursor && d.InspectionExpiryDate >= today &&
                    (d.InspectionReminderDays ?? Device.DefaultInspectionReminderDays) >=
                        EF.Functions.DateDiffDay(scheduledDay, d.InspectionExpiryDate))
                .OrderBy(d => d.Id)
                .Select(d => new { d.Id, d.DeviceCode, d.Name, d.OrganizationId, d.InspectionExpiryDate })
                .Take(200).ToListAsync(token);
            if (devices.Count == 0) break;
            cursor = devices[^1].Id;

            foreach (var device in devices)
            foreach (var recipient in recipients.Where(r => r.Admin ||
                         OrganizationScopeHelper.IsOrganizationAllowed(device.OrganizationId, r.Organizations)))
            {
                candidateCount++;
                if (dryRun) continue;
                var expiry = device.InspectionExpiryDate!.Value.Date;
                var now = DateTime.UtcNow;
                var lease = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc).AddMinutes(5);
                var claimed = await db.Database.ExecuteSqlInterpolatedAsync($"""
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;
                    BEGIN TRANSACTION;
                    IF NOT EXISTS (SELECT 1 FROM dbo.InspectionReminderDelivery WITH (UPDLOCK, HOLDLOCK)
                        WHERE DeviceId = {device.Id} AND InspectionExpiryDate = {expiry} AND RecipientUserId = {recipient.Id})
                        INSERT dbo.InspectionReminderDelivery (DeviceId, InspectionExpiryDate, RecipientUserId)
                        VALUES ({device.Id}, {expiry}, {recipient.Id});
                    SET NOCOUNT OFF;
                    UPDATE dbo.InspectionReminderDelivery
                    SET LeaseUntilUtc = {lease}, LastAttemptAtUtc = {now}, AttemptCount = AttemptCount + 1
                    WHERE DeviceId = {device.Id} AND InspectionExpiryDate = {expiry} AND RecipientUserId = {recipient.Id}
                        AND SentAtUtc IS NULL AND AttemptCount < 5
                        AND (LeaseUntilUtc IS NULL OR LeaseUntilUtc <= {now})
                        AND (NextAttemptAtUtc IS NULL OR NextAttemptAtUtc <= {now});
                    COMMIT TRANSACTION;
                    """, token);
                if (claimed == 0)
                {
                    // Another worker can hold a lease or a previous run may have scheduled a retry.
                    continue;
                }

                using var sendTimeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                sendTimeout.CancelAfter(TimeSpan.FromSeconds(60));
                var sent = await email.TrySendAsync(recipient.Email, "Nhắc hạn kiểm định thiết bị",
                    $"Thiết bị: {device.Name}\nMã thiết bị: {device.DeviceCode ?? device.Id.ToString()}\nHạn kiểm định: {expiry:dd/MM/yyyy}",
                    false, sendTimeout.Token);
                var completed = DateTime.UtcNow;
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE dbo.InspectionReminderDelivery
                    SET SentAtUtc = {(sent ? completed : (DateTime?)null)},
                        NextAttemptAtUtc = {(sent ? (DateTime?)null : completed.AddMinutes(15))},
                        LastError = {(sent ? null : "SMTP send failed. See service log.")}, LeaseUntilUtc = NULL
                    WHERE DeviceId = {device.Id} AND InspectionExpiryDate = {expiry}
                        AND RecipientUserId = {recipient.Id} AND LeaseUntilUtc = {lease};
                    """, CancellationToken.None);
                if (sent) sentCount++;
                else retry = true;
            }
        }

        if (!dryRun && !retry)
        {
            await db.Database.OpenConnectionAsync(token);
            await using var pending = db.Database.GetDbConnection().CreateCommand();
            pending.CommandText = """
                SELECT TOP (1) 1 FROM dbo.InspectionReminderDelivery
                WHERE SentAtUtc IS NULL AND AttemptCount < 5 AND InspectionExpiryDate >= @Today
                    AND (LeaseUntilUtc > SYSUTCDATETIME() OR NextAttemptAtUtc > SYSUTCDATETIME());
                """;
            pending.Parameters.Add(new SqlParameter("@Today", today));
            retry = await pending.ExecuteScalarAsync(token) != null;
        }

        logger.LogInformation("Inspection reminders: dry run {DryRun}, candidates {Candidates}, sent {Sent}",
            dryRun, candidateCount, sentCount);
        return retry;
    }
}
