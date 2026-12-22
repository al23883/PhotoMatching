using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;

namespace Veriworn.Data;

/// <summary>Who belongs to which company, and creating companies.</summary>
public static class CompanyAccess
{
    public static Task<bool> IsMemberAsync(this VeriwornDbContext db, string? uid, int companyId) =>
        db.CompanyMembers.AnyAsync(m => m.UserId == uid && m.CompanyId == companyId);

    public static Task<CompanyRole?> RoleInAsync(this VeriwornDbContext db, string? uid, int companyId) =>
        db.CompanyMembers.Where(m => m.UserId == uid && m.CompanyId == companyId).Select(m => (CompanyRole?)m.Role).FirstOrDefaultAsync();

    /// <summary>Creates a company with the user as its Company Admin, with a web address name made from its name.</summary>
    public static async Task<Company> CreateCompanyAsync(this VeriwornDbContext db, string name, string adminId)
    {
        name = name.Trim();
        var company = new Company { Name = name, Slug = await db.FreeSlugAsync(name) };
        company.Members.Add(new CompanyMember { UserId = adminId, Role = CompanyRole.CompanyAdmin });
        db.Companies.Add(company);
        await db.SaveChangesAsync();
        return company;
    }

    /// <summary>A web address name for a new company that no other company has.</summary>
    private static async Task<string> FreeSlugAsync(this VeriwornDbContext db, string name)
    {
        var slug = CompanySlug.From(name);
        var free = slug;
        for (var n = 2; await db.Companies.AnyAsync(c => c.Slug == free); n++) free = CompanySlug.Numbered(slug, n);
        return free;
    }
}
