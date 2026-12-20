using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Controllers;
using Veriworn.API.Filters;

namespace Veriworn.Tests;

/// <summary>Guards the rule that everything a company owns is reached through its address.</summary>
public class CompanyRoutesTests
{
    // Controllers that hold nothing of a company's, or (Verify) are public on purpose. Anything new must either be reached
    // through a company or be added here deliberately.
    private static readonly string[] OutsideCompanies = ["AuthController", "CompaniesController", "LookupsController", "ProfileController", "VerifyController"];

    private static IEnumerable<Type> Controllers => typeof(BaseController).Assembly.GetTypes()
        .Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(ControllerBase)) && t.Namespace?.EndsWith(".Administrator") != true);

    [Fact]
    public void Every_other_controller_checks_the_company_in_the_address()
    {
        foreach (var c in Controllers.Where(t => !OutsideCompanies.Contains(t.Name)))
        {
            Assert.True(c.IsSubclassOf(typeof(CompanyBaseController)), $"{c.Name} isn't reached through a company.");
            Assert.StartsWith(CompanyBaseController.Prefix, c.GetCustomAttribute<RouteAttribute>()!.Template);
            Assert.NotNull(c.GetCustomAttribute<AuthorizeAttribute>(inherit: true));
            // One check per request: a controller's own replaces the one it inherits.
            Assert.Single(c.GetCustomAttributes<CompanyAccessAttribute>(inherit: true));
        }
    }

    [Fact]
    public void Only_settings_let_a_site_admin_in_without_being_a_member() =>
        Assert.Equal([nameof(CompanySettingsController)],
            Controllers.Where(t => t.GetCustomAttribute<CompanyAccessAttribute>(inherit: true)?.AllowSiteAdmin == true).Select(t => t.Name));
}
