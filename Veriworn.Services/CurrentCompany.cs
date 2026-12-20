using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Data;
using Veriworn.Services.Interfaces;

namespace Veriworn.Services;

/// <summary>One per request, so access is checked afresh every time: removing a member takes effect straight away.</summary>
public sealed class CurrentCompany(VeriwornDbContext db, ICurrentUser currentUser) : ICurrentCompany
{
    public int? Id { get; private set; }
    public string? Slug { get; private set; }
    public CompanyRole? Role { get; private set; }

    public async Task<bool> OpenAsync(string? slug, bool allowSiteAdmin = false, CancellationToken ct = default)
    {
        (Id, Slug, Role) = (null, null, null);
        if (currentUser.Id is not { } uid || string.IsNullOrWhiteSpace(slug)) return false;
        var found = await db.Companies.AsNoTracking().Where(c => c.Slug == slug)
            .Select(c => new { c.Id, c.Slug, Role = c.Members.Where(m => m.UserId == uid).Select(m => (CompanyRole?)m.Role).FirstOrDefault() })
            .FirstOrDefaultAsync(ct);
        if (found is null) return false;
        var role = found.Role ?? (allowSiteAdmin && currentUser.IsSiteAdmin ? CompanyRole.Owner : null);
        if (role is null) return false;
        (Id, Slug, Role) = (found.Id, found.Slug, role);
        return true;
    }
}
