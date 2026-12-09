using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using QLTBYT.API.Data;
using QLTBYT.API.Helpers;
using QLTBYT.API.Services;

namespace QLTBYT.API.Authorization;

public sealed class DeviceOrganizationScopeFilter : IAsyncActionFilter
{
    private readonly DeviceAuthorization _authorization;
    private readonly CurrentUserService _user;
    private readonly AppDbContext _db;

    public DeviceOrganizationScopeFilter(DeviceAuthorization authorization, CurrentUserService user, AppDbContext db)
    {
        _authorization = authorization;
        _user = user;
        _db = db;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (_authorization.Enabled && !await LoadCurrentScopeAsync(context.HttpContext.RequestAborted))
        {
            context.Result = new ForbidResult();
            return;
        }

        await next();
    }

    internal async Task<bool> LoadCurrentScopeAsync(CancellationToken cancellationToken)
    {
        var scope = await (
            from user in _db.UserAccounts
            join role in _db.Roles on user.RoleId equals (int?)role.Id
            where user.Id == _user.UserId && role.IsActive
            select new { user.OrganizationIds, role.Code, role.IsSystem })
            .SingleOrDefaultAsync(cancellationToken);
        if (scope is null) return false;

        var global = scope.IsSystem &&
            scope.Code is RoleAdministrationGuard.SystemAdminCode or "EQUIPMENT_TECHNICIAN";
        _user.SetOrganizationScope(!global, OrganizationScopeHelper.ParseOrganizationIds(scope.OrganizationIds));
        return true;
    }
}
