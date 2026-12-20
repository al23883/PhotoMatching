using Veriworn.Services.Models.Companies;

namespace Veriworn.Services.Models.Auth;

/// <summary>The signed-in user and the companies they belong to.</summary>
public sealed record ApiMeResponse(
    string Id,
    string? Email,
    string? DisplayName,
    bool IsAdmin,
    List<ApiMyCompanyResponse> Companies);
