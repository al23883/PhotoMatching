using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;

namespace Veriworn.API.Helpers;

/// <summary>
/// Checks a sign-in against the database on every request. The cookie remembers who someone is and whether they are a
/// site admin, so without this a person who is deleted, locked or no longer an admin would carry on until it was renewed.
/// </summary>
public static class SignInCheck
{
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var services = context.HttpContext.RequestServices;
        var claims = services.GetRequiredService<IOptions<IdentityOptions>>().Value.ClaimsIdentity;
        var id = context.Principal?.FindFirstValue(claims.UserIdClaimType);
        var db = services.GetRequiredService<VeriwornDbContext>();
        var user = id is null ? null : await db.Users.AsNoTracking().Where(u => u.Id == id)
            .Select(u => new
            {
                u.SecurityStamp, u.LockoutEnd,
                IsAdmin = db.UserRoles.Any(r => r.UserId == u.Id && db.Roles.Any(x => x.Id == r.RoleId && x.Name == Roles.Admin)),
            })
            .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

        // The stamp changes with the password, which ends every other sign-in.
        if (user is null || IsLockedByAdmin(user.LockoutEnd) || user.SecurityStamp != context.Principal!.FindFirstValue(claims.SecurityStampClaimType))
        {
            context.RejectPrincipal();
            return;
        }
        if (user.IsAdmin == context.Principal!.IsInRole(Roles.Admin)) return;

        // Made an admin, or no longer one: they stay signed in, with the rights they have now.
        var signIn = services.GetRequiredService<SignInManager<AppUser>>();
        if (await signIn.UserManager.FindByIdAsync(id!) is not { } current) { context.RejectPrincipal(); return; }
        context.ReplacePrincipal(await signIn.CreateUserPrincipalAsync(current));
        context.ShouldRenew = true;
    }

    /// <summary>
    /// An admin's lock has no end. The few minutes' lock after wrong passwords only stops new sign-ins: otherwise anyone
    /// could sign someone out by guessing at their password.
    /// </summary>
    public static bool IsLockedByAdmin(DateTimeOffset? lockoutEnd) => lockoutEnd > DateTimeOffset.UtcNow.AddYears(1);
}
