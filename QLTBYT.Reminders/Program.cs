using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QLTBYT.API.Configuration;
using QLTBYT.API.Data;
using QLTBYT.API.Services;
using QLTBYT.Reminders;

await Host.CreateDefaultBuilder(args)
    .UseContentRoot(AppContext.BaseDirectory)
    .UseWindowsService(options => options.ServiceName = "QLTBYT-InspectionReminders")
    .ConfigureAppConfiguration((_, config) =>
    {
        config.Sources.Clear();
        config.SetBasePath(AppContext.BaseDirectory)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Smtp:Host"] = "pro214.emailserver.vn",
                ["Smtp:Port"] = "465",
                ["Smtp:UseSsl"] = "true",
                ["Smtp:User"] = "info@dvctechflow.com",
                ["Smtp:From"] = "info@dvctechflow.com"
            })
            .AddJsonFile("reminders.settings.json", optional: true)
            .AddEnvironmentVariables()
            .AddCommandLine(args);
    })
    .ConfigureServices((context, services) =>
    {
        var connection = context.Configuration.GetSection("ConnectionStrings")["DefaultConnection"];
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection for the reminder service.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connection));
        services.Configure<SmtpSettings>(context.Configuration.GetSection("Smtp"));
        services.AddSingleton<MailKitEmailNotificationService>();
        services.AddHostedService<InspectionReminderWorker>();
    })
    .Build()
    .RunAsync();
