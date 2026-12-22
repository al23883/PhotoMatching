using System.Linq.Expressions;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Models.Admin;

namespace Veriworn.Services.Helpers;

public static class AdminMapper
{
    /// <summary>Database projection for the admin companies list, with each company's member and content counts.</summary>
    public static Expression<Func<Company, ApiAdminCompanyResponse>> ToAdminCompany(VeriwornDbContext db) => c => new ApiAdminCompanyResponse(
        c.Id, c.Slug, c.Name, c.CreatedUtc, c.PrimaryColor, c.LogoFileId != null, c.LogoUpdatedUtc,
        c.Members.Count,
        c.Members.Where(m => m.Role == CompanyRole.CompanyAdmin).Select(m => m.User!.Email).ToList(),
        db.Shirts.Count(s => s.CompanyId == c.Id),
        db.Libraries.Count(l => l.CompanyId == c.Id),
        db.Runs.Count(r => r.CompanyId == c.Id));
}
