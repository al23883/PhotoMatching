using System.Linq.Expressions;
using System.Text.Json;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Models.Companies;

namespace Veriworn.Services.Helpers;

public static class CompanyMapper
{
    /// <summary>Database projection for a company's members.</summary>
    public static readonly Expression<Func<CompanyMember, ApiCompanyMemberResponse>> ToMember = m => new ApiCompanyMemberResponse(
        m.UserId, m.User!.Email, m.User.DisplayName, m.Role, m.JoinedUtc);

    /// <summary>True for roles that can change a company's settings and members.</summary>
    public static bool CanManage(CompanyRole? r) => r is CompanyRole.Owner or CompanyRole.Admin;

    public static ApiCompanySettingsResponse ToSettings(this Company c, CompanyRole access) => new(
        c.Id, c.Slug, c.Name, c.LegalName, c.Tagline, c.RegistrationNumber,
        c.Email, c.Phone, c.Website, c.Address,
        c.PrimaryColor, c.SecondaryColor,
        c.LogoFileId is not null,
        c.LogoUpdatedUtc?.Ticks,
        ParseJson(c.ReportTemplateJson),
        ParseJson(c.CertificateTemplateJson),
        ParseJson(c.AppStyleJson),
        access,
        CanManage(access),
        c.ClaudeApiKeyProtected is not null,
        CanManage(access) ? c.ClaudeApiKeyHint : null,
        CanManage(access) ? c.ClaudeApiKeyUpdatedUtc : null);

    /// <summary>Copies the request onto the company, trimming and cutting each field to its column size.</summary>
    public static Company Apply(this Company c, string name, ApiUpdateCompanyRequest r)
    {
        c.Name = name;
        c.LegalName = Text.Clean(r.LegalName, 200);
        c.Tagline = Text.Clean(r.Tagline, 200);
        c.RegistrationNumber = Text.Clean(r.RegistrationNumber, 100);
        c.Email = Text.Clean(r.Email, 200);
        c.Phone = Text.Clean(r.Phone, 50);
        c.Website = Text.Clean(r.Website, 200);
        c.Address = Text.Clean(r.Address, 500);
        c.PrimaryColor = Text.Clean(r.PrimaryColor, 9)?.ToUpperInvariant();
        c.SecondaryColor = Text.Clean(r.SecondaryColor, 9)?.ToUpperInvariant();
        return c;
    }

    internal static JsonElement? ParseJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { using var d = JsonDocument.Parse(json); return d.RootElement.Clone(); } catch (JsonException) { return null; }
    }
}
