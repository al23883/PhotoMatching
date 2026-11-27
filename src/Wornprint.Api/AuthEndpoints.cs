using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wornprint.Data;

namespace Wornprint.Api;

// CompanyName: the company the new user starts in (they become its owner). Defaults to their name.
public record RegisterInput(string Email, string Password, string? DisplayName, string? CompanyName = null);
// RememberMe: keep the sign-in cookie after the browser closes (14 days, renewed while used); otherwise it ends with the browser session.
public record LoginInput(string Email, string Password, bool RememberMe = true);

public static class AuthExt
{
    /// <summary>The current user's id, or null when not signed in.</summary>
    public static string? Uid(this ClaimsPrincipal p) => p.FindFirstValue(ClaimTypes.NameIdentifier);
}

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/auth");

        g.MapPost("/register", async (RegisterInput input, UserManager<AppUser> users, SignInManager<AppUser> signIn, WornprintDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(input.Email) || string.IsNullOrWhiteSpace(input.Password))
                return Results.BadRequest("Email and password are required.");
            var user = new AppUser { UserName = input.Email.Trim(), Email = input.Email.Trim(), DisplayName = input.DisplayName?.Trim() };
            var result = await users.CreateAsync(user, input.Password);
            if (!result.Succeeded)
                return Results.BadRequest(string.Join(" ", result.Errors.Select(e => e.Description)));
            // Everyone starts in a company of their own (others can add them to theirs later).
            var companyName = input.CompanyName?.Trim() is { Length: > 0 } cn ? cn : (user.DisplayName is { Length: > 0 } dn ? dn : user.Email!);
            await db.CreateCompanyAsync(companyName.Length > 200 ? companyName[..200] : companyName, user.Id);
            // The very first account created becomes the admin, and joins any companies left with nobody in them.
            if (users.Users.Count() == 1)
            {
                await users.AddToRoleAsync(user, Seeder.AdminRole);
                var empty = await db.Companies.Where(c => !c.Members.Any()).Select(c => c.Id).ToListAsync();
                db.CompanyMembers.AddRange(empty.Select(id => new CompanyMember { CompanyId = id, UserId = user.Id, Role = CompanyRole.Owner }));
                await db.SaveChangesAsync();
            }
            await signIn.SignInAsync(user, isPersistent: true);
            return Results.Ok(await MeAsync(user, users, db));
        });

        g.MapPost("/login", async (LoginInput input, SignInManager<AppUser> signIn, UserManager<AppUser> users, WornprintDbContext db) =>
        {
            var user = await users.FindByEmailAsync(input.Email?.Trim() ?? "");
            if (user is null) return Results.Unauthorized();
            var result = await signIn.PasswordSignInAsync(user, input.Password ?? "", isPersistent: input.RememberMe, lockoutOnFailure: true);
            if (!result.Succeeded) return Results.Unauthorized();
            return Results.Ok(await MeAsync(user, users, db));
        });

        g.MapPost("/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        });

        g.MapGet("/me", async (ClaimsPrincipal principal, UserManager<AppUser> users, WornprintDbContext db) =>
        {
            if (principal.Identity?.IsAuthenticated != true) return Results.Unauthorized();
            var user = await users.GetUserAsync(principal);
            return user is null ? Results.Unauthorized() : Results.Ok(await MeAsync(user, users, db));
        });
    }

    internal static async Task<object> MeAsync(AppUser user, UserManager<AppUser> users, WornprintDbContext db)
    {
        var current = await db.CurrentCompanyIdAsync(user.Id);
        return new
        {
            user.Id,
            user.Email,
            user.DisplayName,
            IsAdmin = await users.IsInRoleAsync(user, Seeder.AdminRole),
            CurrentCompanyId = current,
            Companies = await CompanyEndpoints.MyCompaniesAsync(db, user.Id, current),
        };
    }
}
