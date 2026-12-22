using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Veriworn.API.Controllers;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;

namespace Veriworn.Tests;

/// <summary>Every address says who may use it, so a new one can't be left open by mistake.</summary>
public class ControllerAccessTests
{
    // Used before signing in, or public on purpose. Anything new must be added here deliberately.
    private static readonly string[] Open =
        ["AuthController.Setup", "AuthController.Register", "AuthController.Login", "AuthController.Logout", "AuthController.Me",
         "VerifyController.Get", "VerifyController.Photo", "VerifyController.Logo", "VerifyController.Signature"];

    private static IEnumerable<Type> Controllers => typeof(BaseController).Assembly.GetTypes()
        .Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(ControllerBase)));

    [Fact]
    public void Only_the_listed_addresses_work_without_signing_in()
    {
        var open = Controllers.SelectMany(c => c.GetMethods().Where(m => m.GetCustomAttributes<HttpMethodAttribute>(true).Any())
            .Where(m => m.GetCustomAttribute<AllowAnonymousAttribute>(true) is not null || c.GetCustomAttribute<AllowAnonymousAttribute>(true) is not null
                || (m.GetCustomAttribute<AuthorizeAttribute>(true) is null && c.GetCustomAttribute<AuthorizeAttribute>(true) is null))
            .Select(m => $"{c.Name}.{m.Name}"));
        Assert.Equal(Open.Order(), open.Order());
    }

    [Fact]
    public void Every_administration_address_needs_a_site_admin()
    {
        var admin = Controllers.Where(c => c.Namespace?.EndsWith(".Administrator") == true
            || c.GetCustomAttribute<RouteAttribute>()?.Template.StartsWith("api/admin") == true).ToList();
        Assert.NotEmpty(admin);
        Assert.All(admin, c =>
        {
            Assert.StartsWith("api/admin/", c.GetCustomAttribute<RouteAttribute>()!.Template);
            Assert.Contains(c.GetCustomAttributes<AuthorizeAttribute>(true), a => a.Roles == Roles.Admin);
        });
    }
}
