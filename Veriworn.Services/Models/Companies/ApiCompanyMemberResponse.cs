using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Companies;

public sealed record ApiCompanyMemberResponse(string UserId, string? Email, string? DisplayName, CompanyRole Role, DateTime JoinedUtc);
