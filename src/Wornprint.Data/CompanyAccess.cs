using Microsoft.EntityFrameworkCore;

namespace Wornprint.Data;

/// <summary>
/// Who can see what. Lists show the user's current company; a single shirt, library or report can be opened by
/// anyone who is a member of the company it belongs to (so links keep working after switching company).
/// </summary>
public static class CompanyAccess
{
    /// <summary>The ids of every company the user belongs to, as a query (use with <c>.Contains</c> inside other queries).</summary>
    public static IQueryable<int> MyCompanyIds(this WornprintDbContext db, string? uid) =>
        db.CompanyMembers.Where(m => m.UserId == uid).Select(m => m.CompanyId);

    public static Task<bool> IsMemberAsync(this WornprintDbContext db, string? uid, int companyId) =>
        db.CompanyMembers.AnyAsync(m => m.UserId == uid && m.CompanyId == companyId);

    public static Task<CompanyRole?> RoleInAsync(this WornprintDbContext db, string? uid, int companyId) =>
        db.CompanyMembers.Where(m => m.UserId == uid && m.CompanyId == companyId).Select(m => (CompanyRole?)m.Role).FirstOrDefaultAsync();

    /// <summary>
    /// The company the user is working in. Falls back to their first company (and remembers it) when none is set or
    /// they have left the one that was. Null only for a user who belongs to no company.
    /// </summary>
    public static async Task<int?> CurrentCompanyIdAsync(this WornprintDbContext db, string? uid)
    {
        if (uid is null) return null;
        var current = await db.Users.Where(u => u.Id == uid).Select(u => u.CurrentCompanyId).FirstOrDefaultAsync();
        if (current is int c && await db.IsMemberAsync(uid, c)) return c;
        var first = await db.CompanyMembers.Where(m => m.UserId == uid)
            .OrderBy(m => m.JoinedUtc).ThenBy(m => m.CompanyId).Select(m => (int?)m.CompanyId).FirstOrDefaultAsync();
        if (first != current)
            await db.Users.Where(u => u.Id == uid).ExecuteUpdateAsync(s => s.SetProperty(u => u.CurrentCompanyId, first));
        return first;
    }

    /// <summary>Creates a company with the user as its owner, and makes it their current company.</summary>
    public static async Task<Company> CreateCompanyAsync(this WornprintDbContext db, string name, string ownerId)
    {
        var company = new Company { Name = name.Trim() };
        company.Members.Add(new CompanyMember { UserId = ownerId, Role = CompanyRole.Owner });
        db.Companies.Add(company);
        await db.SaveChangesAsync();
        await db.Users.Where(u => u.Id == ownerId).ExecuteUpdateAsync(s => s.SetProperty(u => u.CurrentCompanyId, company.Id));
        return company;
    }
}
