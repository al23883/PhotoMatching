using Wornprint.Data;

namespace Wornprint.Services.Models.Companies;

public sealed record ApiCompanyMemberResponse(string UserId, string? Email, string? DisplayName, CompanyRole Role, DateTime JoinedUtc);
