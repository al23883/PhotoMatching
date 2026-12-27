using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Auth;

namespace Veriworn.Services;

public sealed class AuthService(
    UserManager<AppUser> users,
    SignInManager<AppUser> signIn,
    VeriwornDbContext db,
    ICompanyService companies,
    ICurrentUser currentUser) : IAuthService
{
    public async Task<ApiSetupResponse> GetSetupAsync() => new(!await users.Users.AnyAsync());

    public async Task<ServiceResult<ApiMeResponse>> RegisterAsync(ApiRegisterRequest request)
    {
        // There's no public sign-up: after the first account, only an admin creates them (Admin > Users).
        if (await users.Users.AnyAsync()) return ServiceError.BadRequest("New accounts are created by an administrator. Ask yours to add you.");
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return ServiceError.BadRequest("Email and password are required.");
        var user = new AppUser { UserName = request.Email.Trim(), Email = request.Email.Trim(), DisplayName = request.DisplayName?.Trim() };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded) return ServiceError.BadRequest(Text.Errors(result));

        // They start in a company of their own.
        var companyName = request.CompanyName?.Trim() is { Length: > 0 } cn ? cn : (user.DisplayName is { Length: > 0 } dn ? dn : user.Email!);
        await db.CreateCompanyAsync(companyName.Length > 200 ? companyName[..200] : companyName, user.Id);

        // The first account is the admin, and joins any companies left with nobody in them.
        await users.AddToRoleAsync(user, Roles.Admin);
        var empty = await db.Companies.Where(c => !c.Members.Any()).Select(c => c.Id).ToListAsync();
        db.CompanyMembers.AddRange(empty.Select(id => new CompanyMember { CompanyId = id, UserId = user.Id, Role = CompanyRole.CompanyAdmin }));
        await db.SaveChangesAsync();
        await signIn.SignInAsync(user, isPersistent: true);
        return await MeAsync(user);
    }

    public async Task<ServiceResult<ApiMeResponse>> LoginAsync(ApiLoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
        if (user is null || await users.IsLockedOutAsync(user))
        {
            // Takes as long as checking a real password, so the wait doesn't give away which emails have an account.
            users.PasswordHasher.HashPassword(new AppUser(), request.Password ?? "");
            return ServiceError.Unauthorized();
        }
        var result = await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: request.RememberMe, lockoutOnFailure: true);
        if (!result.Succeeded) return ServiceError.Unauthorized();
        return await MeAsync(user);
    }

    public async Task<string?> FindUserIdAsync(string? email) =>
        string.IsNullOrWhiteSpace(email) ? null : (await users.FindByEmailAsync(email.Trim()))?.Id;

    public Task LogoutAsync() => signIn.SignOutAsync();

    public async Task<ServiceResult> ChangePasswordAsync(ApiChangePasswordRequest request)
    {
        var user = await users.GetUserAsync(currentUser.Principal);
        if (user is null) return ServiceError.Unauthorized();
        var check = await signIn.CheckPasswordSignInAsync(user, request.CurrentPassword ?? "", lockoutOnFailure: true);
        if (check.IsLockedOut) return ServiceError.BadRequest("Too many wrong passwords. Wait a few minutes, then try again.");
        if (!check.Succeeded) return ServiceError.BadRequest("Your current password isn't right.");
        if (request.NewPassword == request.CurrentPassword) return ServiceError.BadRequest("Choose a password you're not already using.");
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword!, request.NewPassword ?? "");
        if (!result.Succeeded) return ServiceError.BadRequest(Text.Errors(result));
        // The change ends the user's other sessions; this one carries on.
        await signIn.RefreshSignInAsync(user);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult<ApiMeResponse>> GetMeAsync()
    {
        if (!currentUser.IsAuthenticated) return ServiceError.Unauthorized();
        var user = await users.GetUserAsync(currentUser.Principal);
        if (user is null) return ServiceError.Unauthorized();
        return await MeAsync(user);
    }

    private async Task<ApiMeResponse> MeAsync(AppUser user)
    {
        var isAdmin = await users.IsInRoleAsync(user, Roles.Admin);
        return new(user.Id, user.Email, user.DisplayName, isAdmin, await companies.GetMyCompaniesAsync(user.Id, isAdmin));
    }
}
