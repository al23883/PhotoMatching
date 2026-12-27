using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Admin;

namespace Veriworn.Services;

public sealed class AdminUserService(VeriwornDbContext db, UserManager<AppUser> users, ICurrentUser currentUser) : IAdminUserService
{
    private const string EmailTaken = "A user with that email already exists.";

    public async Task<List<ApiAdminUserResponse>> ListAsync()
    {
        var list = await users.Users.OrderBy(u => u.Email).ToListAsync();
        var memberships = (await db.CompanyMembers.Select(m => new { m.UserId, m.CompanyId, m.Company!.Slug, m.Company.Name, m.Role }).ToListAsync())
            .ToLookup(m => m.UserId);
        var shirts = await db.Shirts.Where(s => s.OwnerId != null).GroupBy(s => s.OwnerId!)
            .Select(x => new { Id = x.Key, Count = x.Count(), Last = x.Max(s => s.CreatedUtc) }).ToDictionaryAsync(x => x.Id);
        var libs = await db.Libraries.Where(l => l.OwnerId != null).GroupBy(l => l.OwnerId!)
            .Select(x => new { Id = x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.Id, x => x.Count);
        var runs = await db.Runs.Where(r => r.OwnerId != null).GroupBy(r => r.OwnerId!)
            .Select(x => new { Id = x.Key, Count = x.Count(), Last = x.Max(r => r.CreatedUtc), Tokens = x.Sum(r => r.InputTokens + r.OutputTokens) })
            .ToDictionaryAsync(x => x.Id);

        var result = new List<ApiAdminUserResponse>();
        foreach (var u in list)
        {
            shirts.TryGetValue(u.Id, out var s);
            runs.TryGetValue(u.Id, out var r);
            var lastActive = new[] { s?.Last, r?.Last }.Max();
            result.Add(new ApiAdminUserResponse(
                u.Id, u.Email, u.DisplayName,
                await users.IsInRoleAsync(u, Roles.Admin),
                u.LockoutEnd is { } end && end > DateTimeOffset.UtcNow,
                u.LockoutEnd, u.AccessFailedCount,
                s?.Count ?? 0,
                libs.GetValueOrDefault(u.Id),
                r?.Count ?? 0,
                r?.Tokens ?? 0,
                lastActive,
                memberships[u.Id].OrderBy(m => m.Name).Select(m => new ApiAdminUserCompanyResponse(m.CompanyId, m.Slug, m.Name, m.Role)).ToList()));
        }
        return result;
    }

    public async Task<ServiceResult<ApiUserCreatedResponse>> CreateAsync(ApiCreateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return ServiceError.BadRequest("Email and password are required.");
        if (request.CompanyId is int pick && !await db.Companies.AnyAsync(c => c.Id == pick)) return ServiceError.BadRequest("That company doesn't exist.");
        if (!Enum.IsDefined(request.CompanyRole)) return ServiceError.BadRequest("Choose a role from the list.");
        var email = request.Email.Trim();
        if (await users.FindByEmailAsync(email) is not null) return ServiceError.BadRequest(EmailTaken);
        var user = new AppUser { UserName = email, Email = email, DisplayName = Text.Clean(request.DisplayName) };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded) return ServiceError.BadRequest(Text.Errors(result));
        if (request.IsAdmin) await users.AddToRoleAsync(user, Roles.Admin);
        if (request.CompanyId is int companyId)
        {
            db.CompanyMembers.Add(new CompanyMember { CompanyId = companyId, UserId = user.Id, Role = request.CompanyRole });
            await db.SaveChangesAsync();
        }
        else await db.CreateCompanyAsync(Text.Clean(request.NewCompanyName) ?? user.DisplayName ?? email, user.Id);
        return new ApiUserCreatedResponse(user.Id);
    }

    public async Task<ServiceResult> SetLockedAsync(string id, ApiLockUserRequest request)
    {
        if (id == currentUser.Id && request.Locked) return ServiceError.BadRequest("You can't lock your own account.");
        var user = await users.FindByIdAsync(id);
        if (user is null) return ServiceError.NotFound();
        await users.SetLockoutEnabledAsync(user, true);
        await users.SetLockoutEndDateAsync(user, request.Locked ? DateTimeOffset.MaxValue : null);
        if (!request.Locked) await users.ResetAccessFailedCountAsync(user);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(string id, ApiUpdateUserRequest request)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return ServiceError.NotFound();
        user.DisplayName = request.DisplayName?.Trim();
        if (!string.IsNullOrWhiteSpace(request.Email) && !string.Equals(request.Email.Trim(), user.Email, StringComparison.OrdinalIgnoreCase))
        {
            var email = request.Email.Trim();
            if (await users.FindByEmailAsync(email) is not null) return ServiceError.BadRequest(EmailTaken);
            user.Email = email;
            user.UserName = email;
        }
        var upd = await users.UpdateAsync(user);
        if (!upd.Succeeded) return ServiceError.BadRequest(Text.Errors(upd));
        var isAdmin = await users.IsInRoleAsync(user, Roles.Admin);
        if (request.IsAdmin && !isAdmin) await users.AddToRoleAsync(user, Roles.Admin);
        // Don't let an admin remove their own admin rights (avoid locking everyone out).
        else if (!request.IsAdmin && isAdmin && user.Id != currentUser.Id) await users.RemoveFromRoleAsync(user, Roles.Admin);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> ResetPasswordAsync(string id, ApiResetPasswordRequest request)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return ServiceError.NotFound();
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, token, request.NewPassword ?? "");
        return result.Succeeded ? ServiceResult.Success() : ServiceError.BadRequest(Text.Errors(result));
    }

    public async Task<ServiceResult> DeleteAsync(string id)
    {
        if (id == currentUser.Id) return ServiceError.BadRequest("You can't delete your own account.");
        var user = await users.FindByIdAsync(id);
        if (user is null) return ServiceError.NotFound();
        await users.DeleteAsync(user);
        return ServiceResult.Success();
    }
}
