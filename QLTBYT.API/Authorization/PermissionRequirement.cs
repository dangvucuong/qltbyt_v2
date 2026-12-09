using Microsoft.AspNetCore.Authorization;

namespace QLTBYT.API.Authorization;

public sealed record PermissionRequirement(string Code) : IAuthorizationRequirement
{
    public const string PolicyPrefix = "permission:";
}
