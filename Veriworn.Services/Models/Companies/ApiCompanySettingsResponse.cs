using System.Text.Json;
using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Companies;

/// <summary>A company's details, branding and templates, with the caller's role in it.</summary>
public sealed record ApiCompanySettingsResponse(
    int Id,
    string Slug,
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
    JsonElement? AppStyle,
    CompanyRole MyRole,
    bool CanManage,
    // The company's Claude API key: whether one is set, and (for owners and admins) its last few characters. The
    // key itself is never sent back.
    bool HasClaudeApiKey,
    string? ClaudeApiKeyHint,
    DateTime? ClaudeApiKeyUpdatedUtc);
