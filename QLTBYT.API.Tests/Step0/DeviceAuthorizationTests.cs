using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using QLTBYT.API.Authorization;
using QLTBYT.API.Controllers;
using Xunit;

namespace QLTBYT.API.Tests.Step0;

public class DeviceAuthorizationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryDeviceActionUsesARegisteredPolicy(bool enabled)
    {
        var options = new AuthorizationOptions();
        options.AddPolicy("AllUsers", p => p.RequireRole("Admin", "Technician", "User"));
        options.AddPolicy("TechnicianAndAbove", p => p.RequireRole("Admin", "Technician"));
        options.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
        options.AddPolicy("ReportsAccess", p => p.RequireRole("Admin", "Technician"));
        options.AddPolicy("WarehouseAccess", p => p.RequireRole("Admin", "User"));
        options.AddPolicy("BiddingAccess", p => p.RequireRole("Admin", "Technician"));
        new DeviceAuthorization(enabled).Register(options);

        var actions = typeof(DevicesController).GetMethods()
            .Where(m => m.IsDefined(typeof(HttpMethodAttribute), inherit: true)).ToList();
        Assert.Equal(26, actions.Count);
        foreach (var action in actions)
        {
            var attribute = Assert.Single(action.GetCustomAttributes<AuthorizeAttribute>());
            var policyName = Assert.IsType<string>(attribute.Policy);
            Assert.StartsWith(DeviceAuthorization.PolicyPrefix, policyName);
            var policy = Assert.IsType<AuthorizationPolicy>(options.GetPolicy(policyName));
            if (enabled)
            {
                var requirement = Assert.Single(policy.Requirements.OfType<PermissionRequirement>());
                Assert.Equal(policyName[DeviceAuthorization.PolicyPrefix.Length..], requirement.Code);
                Assert.Contains(requirement.Code, PermissionCodes.All);
                Assert.Empty(policy.Requirements.OfType<RolesAuthorizationRequirement>());
            }
            else
            {
                Assert.Single(policy.Requirements.OfType<RolesAuthorizationRequirement>());
                Assert.Empty(policy.Requirements.OfType<PermissionRequirement>());
            }
        }
    }
}
