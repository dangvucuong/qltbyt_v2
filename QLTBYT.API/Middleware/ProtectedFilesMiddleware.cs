using Microsoft.EntityFrameworkCore;
using QLTBYT.API.Authorization;
using QLTBYT.API.Data;
using QLTBYT.API.Services;

namespace QLTBYT.API.Middleware;

public sealed class ProtectedFilesMiddleware
{
    private readonly RequestDelegate _next;

    public ProtectedFilesMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;
        var files = path.StartsWithSegments("/files", out var relative);
        if (!files && !path.StartsWithSegments("/captures", out relative) &&
            !path.StartsWithSegments("/hdbaotri", out relative))
        {
            await _next(context);
            return;
        }

        var services = context.RequestServices;
        var user = services.GetRequiredService<CurrentUserService>();
        if (context.User.Identity?.IsAuthenticated != true || user.UserId is not > 0)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var parts = (relative.Value ?? string.Empty).Split('/', StringSplitOptions.RemoveEmptyEntries);
        var legal = files && parts.Length >= 1 && parts[0].Equals("legal", StringComparison.OrdinalIgnoreCase);
        var idIndex = legal ? 1 : 0;
        if (parts.Length <= idIndex + 1 ||
            parts.Any(part => part is "." or ".." || part.Contains('\\') || part.Contains(':')) ||
            !int.TryParse(parts[idIndex], out var id) || id <= 0)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var permission = legal ? PermissionCodes.LegalDocumentsRead : PermissionCodes.DevicesRead;
        var permissions = services.GetRequiredService<IPermissionService>();
        var token = context.RequestAborted;
        var hasPermission = await permissions.HasPermissionAsync(user.UserId.Value, permission, token);
        if (!hasPermission && files && !legal && parts.Length == 3 &&
            (parts[1].Equals("Hinh_anh_su_co", StringComparison.OrdinalIgnoreCase) ||
             parts[1].Equals("BAO_CAO_SU_CO", StringComparison.OrdinalIgnoreCase)))
        {
            hasPermission = await permissions.HasPermissionAsync(user.UserId.Value, PermissionCodes.DeviceEventsRead, token);
        }
        if (!hasPermission ||
            !await services.GetRequiredService<DeviceOrganizationScopeFilter>().LoadCurrentScopeAsync(token))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        bool allowed;
        if (legal)
        {
            var document = await services.GetRequiredService<ILegalDocumentService>().GetByIdAsync(id);
            var requested = "FILELUU/" + string.Join("/", parts);
            allowed = document is not null &&
                string.Equals(document.FilePath?.Replace('\\', '/'), requested, StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            var db = services.GetRequiredService<AppDbContext>();
            var allowedIds = user.OrganizationIds;
            var query = db.Devices.AsNoTracking().Where(device => device.Id == id);
            if (user.MustFilterByOrganization)
                query = query.Where(device => device.OrganizationId.HasValue && allowedIds.Contains(device.OrganizationId.Value));
            allowed = await query.AnyAsync(token);
        }

        if (!allowed)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.Headers.CacheControl = "private, no-store";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["Content-Security-Policy"] = "sandbox";
        await _next(context);
    }
}
