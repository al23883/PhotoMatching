using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wornprint.Data;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Auth;

namespace Wornprint.Services.Implementations;

public sealed class AuthService(
    UserManager<AppUser> users,
    SignInManager<AppUser> signIn,
    WornprintDbContext db,
    ICompanyService companies,
    ICurrentUser currentUser) : IAuthService
{
    public async Task<ServiceResult<ApiMeResponse>> RegisterAsync(ApiRegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return ServiceError.BadRequest("Email and password are required.");
        var user = new AppUser { UserName = request.Email.Trim(), Email = request.Email.Trim(), DisplayName = request.DisplayName?.Trim() };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded) return ServiceError.BadRequest(Text.Errors(result));

        // Everyone starts in a company of their own (others can add them to theirs later).
        var companyName = request.CompanyName?.Trim() is { Length: > 0 } cn ? cn : (user.DisplayName is { Length: > 0 } dn ? dn : user.Email!);
        await db.CreateCompanyAsync(companyName.Length > 200 ? companyName[..200] : companyName, user.Id);

        // The very first account created becomes the admin, and joins any companies left with nobody in them.
        if (users.Users.Count() == 1)
        {
            await users.AddToRoleAsync(user, Roles.Admin);
            var empty = await db.Companies.Where(c => !c.Members.Any()).Select(c => c.Id).ToListAsync();
            db.CompanyMembers.AddRange(empty.Select(id => new CompanyMember { CompanyId = id, UserId = user.Id, Role = CompanyRole.Owner }));
            await db.SaveChangesAsync();
        }
        await signIn.SignInAsync(user, isPersistent: true);
        return await MeAsync(user);
    }

    public async Task<ServiceResult<ApiMeResponse>> LoginAsync(ApiLoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
        if (user is null) return ServiceError.Unauthorized();
        var result = await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: request.RememberMe, lockoutOnFailure: true);
        if (!result.Succeeded) return ServiceError.Unauthorized();
        return await MeAsync(user);
    }

    public Task LogoutAsync() => signIn.SignOutAsync();

    public async Task<ServiceResult<ApiMeResponse>> GetMeAsync()
    {
        if (!currentUser.IsAuthenticated) return ServiceError.Unauthorized();
        var user = await users.GetUserAsync(currentUser.Principal);
        if (user is null) return ServiceError.Unauthorized();
        return await MeAsync(user);
    }

    private async Task<ApiMeResponse> MeAsync(AppUser user)
    {
        var current = await db.CurrentCompanyIdAsync(user.Id);
        return new ApiMeResponse(
            user.Id,
            user.Email,
            user.DisplayName,
            await users.IsInRoleAsync(user, Roles.Admin),
            current,
            await companies.GetMyCompaniesAsync(user.Id, current));
    }
}
