using System.Text.Json;
using Wornprint.Data;

namespace Wornprint.Services.Models.Companies;

/// <summary>A company's details, branding and templates, with the caller's role in it.</summary>
public sealed record ApiCompanySettingsResponse(
    int Id,
    string Name,
    string? LegalName,
    string? Tagline,
    string? RegistrationNumber,
    string? Email,
    string? Phone,
    string? Website,
    string? Address,
    string? PrimaryColor,
    string? SecondaryColor,
    bool HasLogo,
    long? LogoVersion,
    JsonElement? ReportTemplate,
    JsonElement? CertificateTemplate,
    CompanyRole MyRole,
    bool CanManage);
