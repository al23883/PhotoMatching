using System.Text.Json;
using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Companies;

/// <summary>One of the signed-in user's companies, as the dashboard shows it. Slug is its name in web addresses.</summary>
public sealed record ApiMyCompanyResponse(
    int Id,
    string Slug,
    string Name,
    string? Tagline,
    CompanyRole Role,
    bool HasLogo,
    long? LogoVersion,
    string? PrimaryColor,
    string? SecondaryColor,
    JsonElement? AppStyle,
    int Shirts,
    int Results,
    int Members);
