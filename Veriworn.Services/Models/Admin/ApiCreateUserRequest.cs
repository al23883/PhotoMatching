using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Admin;

/// <summary>CompanyId: an existing company to add them to; otherwise NewCompanyName (or their name) starts a company they own.</summary>
public sealed record ApiCreateUserRequest(string Email, string Password, string? DisplayName, bool IsAdmin, int? CompanyId = null,
    CompanyRole CompanyRole = CompanyRole.Member, string? NewCompanyName = null);
