using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using QLTBYT.API.Data;
using QLTBYT.API.Models.Domain;

namespace QLTBYT.API.Services;

internal static class RoleAdministrationGuard
{
    internal const string SystemAdminCode = "SYSTEM_ADMIN";

    internal static async Task<IDbContextTransaction> LockAsync(AppDbContext db)
    {
        var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            await db.Database.ExecuteSqlRawAsync("""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = N'QLTBYT.RoleAdministration',
                    @LockMode = N'Exclusive', @LockTimeout = 10000;
                IF @result < 0 RAISERROR(N'Could not lock role administration.', 16, 1);
                """);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    private static IQueryable<int> SystemAdmins(AppDbContext db) =>
        from user in db.UserAccounts
        join role in db.Roles on user.RoleId equals (int?)role.Id
        where role.IsSystem && role.IsActive && role.Code == SystemAdminCode
        select user.Id;

    internal static Task<bool> IsSystemAdminAsync(AppDbContext db, int? userId) =>
        SystemAdmins(db).AnyAsync(id => id == userId);

    internal static async Task EnsureCanRemoveAdminAsync(AppDbContext db, int userId)
    {
        var admins = SystemAdmins(db);
        if (await admins.AnyAsync(id => id == userId) && !await admins.AnyAsync(id => id != userId))
            throw new InvalidOperationException("Hệ thống phải giữ ít nhất một tài khoản quản trị hệ thống.");
    }

    internal static void Audit(AppDbContext db, int? userId, string content) =>
        db.SystemAuditLogs.Add(new SystemAuditLog { UserId = userId, Content = content, Timestamp = DateTime.Now });
}
