using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using QLTBYT.API.Authorization;
using QLTBYT.API.Services;
using Xunit;

namespace QLTBYT.API.Tests.Step0;

public class PermissionHandlerTests
{
    [Theory]
    [InlineData(true, "42", true, true)]
    [InlineData(true, "42", false, false)]
    [InlineData(true, "invalid", true, false)]
    [InlineData(false, "42", true, false)]
    public async Task ChecksCurrentPermissionWithoutTrustingRoleClaim(
        bool authenticated, string id, bool granted, bool expected)
    {
        var service = new PermissionStub(granted);
        var handler = new PermissionHandler(service);
        var requirement = new PermissionRequirement(PermissionCodes.DevicesUpdate);
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, id),
            new Claim(ClaimTypes.Role, "Admin")
        }, authenticated ? "test" : null);
        var context = new AuthorizationHandlerContext(
            new[] { requirement }, new ClaimsPrincipal(identity), null);

        await handler.HandleAsync(context);

        Assert.Equal(expected, context.HasSucceeded);
        Assert.Equal(authenticated && id == "42", service.WasCalled);
    }

    private sealed class PermissionStub : IPermissionService
    {
        private readonly bool _granted;

        public PermissionStub(bool granted) => _granted = granted;

        public bool WasCalled { get; private set; }

        public Task<bool> HasPermissionAsync(int userId, string code, CancellationToken cancellationToken)
        {
            Assert.Equal(42, userId);
            Assert.Equal(PermissionCodes.DevicesUpdate, code);
            WasCalled = true;
            return Task.FromResult(_granted);
        }
    }
}
