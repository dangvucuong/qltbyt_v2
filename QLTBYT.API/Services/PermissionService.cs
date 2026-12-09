using Microsoft.EntityFrameworkCore;
using QLTBYT.API.Authorization;
using QLTBYT.API.Data;

namespace QLTBYT.API.Services;

public sealed class PermissionService : IPermissionService
{
    private const string SystemAdminRoleCode = "SYSTEM_ADMIN";
    private readonly AppDbContext _db;

    public PermissionService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<bool> HasPermissionAsync(
        int userId, string code, CancellationToken cancellationToken = default)
    {
        if (userId <= 0 || !PermissionCodes.All.Contains(code, StringComparer.Ordinal))
            return false;

        var systemAdminOnly = PermissionCodes.IsSystemAdminOnly(code);

        return await (
            from account in _db.UserAccounts
            join role in _db.Roles on account.RoleId equals (int?)role.Id
            where account.Id == userId && role.IsActive
            where (role.IsSystem && role.Code == SystemAdminRoleCode)
                || (!systemAdminOnly && (
                    from link in _db.RolePermissions
                    join permission in _db.Permissions on link.PermissionId equals permission.Id
                    where link.RoleId == role.Id && permission.Code == code
                    select link).Any())
            select account.Id
        ).AnyAsync(cancellationToken);
    }
}
