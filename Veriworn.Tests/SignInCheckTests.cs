using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Veriworn.API.Helpers;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;

namespace Veriworn.Tests;

/// <summary>Taking someone's access away works at once, even while they are signed in.</summary>
public class SignInCheckTests
{
    /// <summary>Signs Bob in, changes something, then makes his next request: who he is on it (null when signed out).</summary>
    private static async Task<ClaimsPrincipal?> NextRequestAsync(bool startsAsAdmin, Func<UserManager<AppUser>, AppUser, Task> change)
    {
        var name = Guid.NewGuid().ToString();
        var services = new ServiceCollection().AddLogging().AddHttpContextAccessor().AddDbContext<VeriwornDbContext>(o => o.UseInMemoryDatabase(name));
        services.AddIdentity<AppUser, IdentityRole>().AddEntityFrameworkStores<VeriwornDbContext>();
        await using var root = services.BuildServiceProvider();
        await using var scope = root.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var users = sp.GetRequiredService<UserManager<AppUser>>();
        await sp.GetRequiredService<RoleManager<IdentityRole>>().CreateAsync(new IdentityRole(Roles.Admin));
        var bob = new AppUser { UserName = "bob", Email = "bob@example.test" };
        Assert.True((await users.CreateAsync(bob)).Succeeded);
        if (startsAsAdmin) await users.AddToRoleAsync(bob, Roles.Admin);
        var cookie = await sp.GetRequiredService<SignInManager<AppUser>>().CreateUserPrincipalAsync(bob);

        await change(users, bob);
        var context = new CookieValidatePrincipalContext(new DefaultHttpContext { RequestServices = sp },
            new AuthenticationScheme("test", null, typeof(CookieAuthenticationHandler)), new CookieAuthenticationOptions(),
            new AuthenticationTicket(cookie, "test"));
        await SignInCheck.ValidateAsync(context);
        return context.Principal;
    }

    [Fact]
    public async Task Nothing_changed_stays_signed_in_with_the_same_rights()
    {
        Assert.True((await NextRequestAsync(true, (_, _) => Task.CompletedTask))!.IsInRole(Roles.Admin));
        Assert.False((await NextRequestAsync(false, (_, _) => Task.CompletedTask))!.IsInRole(Roles.Admin));
    }

    [Fact]
    public async Task Someone_no_longer_an_admin_loses_it_at_once_but_stays_signed_in()
    {
        var me = await NextRequestAsync(true, (users, bob) => users.RemoveFromRoleAsync(bob, Roles.Admin));
        Assert.NotNull(me);
        Assert.False(me.IsInRole(Roles.Admin));
    }

    [Fact]
    public async Task Someone_made_an_admin_is_one_at_once() =>
        Assert.True((await NextRequestAsync(false, (users, bob) => users.AddToRoleAsync(bob, Roles.Admin)))!.IsInRole(Roles.Admin));

    [Fact]
    public async Task Locked_deleted_or_given_a_new_password_is_signed_out()
    {
        Assert.Null(await NextRequestAsync(false, (users, bob) => users.SetLockoutEndDateAsync(bob, DateTimeOffset.MaxValue)));
        Assert.Null(await NextRequestAsync(false, (users, bob) => users.DeleteAsync(bob)));
        Assert.Null(await NextRequestAsync(false, (users, bob) => users.UpdateSecurityStampAsync(bob)));
    }

    [Fact]
    public async Task Wrong_password_guesses_by_someone_else_do_not_sign_them_out() =>
        Assert.NotNull(await NextRequestAsync(false, (users, bob) => users.SetLockoutEndDateAsync(bob, DateTimeOffset.UtcNow.AddMinutes(5))));
}
