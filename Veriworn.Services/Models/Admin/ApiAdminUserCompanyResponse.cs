using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Admin;

public sealed record ApiAdminUserCompanyResponse(int Id, string Slug, string Name, CompanyRole Role);
