using Wornprint.Data;

namespace Wornprint.Services.Models.Admin;

public sealed record ApiAdminUserCompanyResponse(int Id, string Name, CompanyRole Role);
