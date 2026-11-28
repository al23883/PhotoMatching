using Wornprint.Data;

namespace Wornprint.Services.Models.Companies;

/// <summary>One of the signed-in user's companies.</summary>
public sealed record ApiMyCompanyResponse(int Id, string Name, CompanyRole Role, bool HasLogo, long? LogoVersion, string? PrimaryColor, bool IsCurrent);
