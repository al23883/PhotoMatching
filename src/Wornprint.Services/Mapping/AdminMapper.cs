using System.Linq.Expressions;
using Wornprint.Data;
using Wornprint.Services.Models.Admin;

namespace Wornprint.Services.Mapping;

public static class AdminMapper
{
    /// <summary>Database projection for the admin companies list, with each company's member and content counts.</summary>
    public static Expression<Func<Company, ApiAdminCompanyResponse>> ToAdminCompany(WornprintDbContext db) => c => new ApiAdminCompanyResponse(
        c.Id, c.Name, c.CreatedUtc, c.PrimaryColor, c.LogoFileId != null, c.LogoUpdatedUtc,
        c.Members.Count,
        c.Members.Where(m => m.Role == CompanyRole.Owner).Select(m => m.User!.Email).ToList(),
        db.Shirts.Count(s => s.CompanyId == c.Id),
        db.Libraries.Count(l => l.CompanyId == c.Id),
        db.Runs.Count(r => r.CompanyId == c.Id));
}
