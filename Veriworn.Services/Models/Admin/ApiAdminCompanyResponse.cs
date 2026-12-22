namespace Veriworn.Services.Models.Admin;

/// <summary>A company on the admin companies list. LogoVersion is the time the logo last changed.</summary>
public sealed record ApiAdminCompanyResponse(
    int Id,
    string Slug,
    string Name,
    DateTime CreatedUtc,
    string? PrimaryColor,
    bool HasLogo,
    DateTime? LogoVersion,
    int Members,
    List<string?> CompanyAdmins,
    int Shirts,
    int Libraries,
    int Runs);
