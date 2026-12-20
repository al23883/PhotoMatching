using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

/// <summary>
/// A business that issues reports and certificates. Shirts, photo libraries and reports belong to a company, not to a
/// person, so everyone in the company works on the same data. Each user belongs to one or more companies.
/// </summary>
public class Company
{
    public int Id { get; set; }
    /// <summary>Trading name, shown next to the logo on reports and certificates.</summary>
    public string Name { get; set; } = "";
    /// <summary>
    /// The company's name in web addresses, e.g. "iconic-football-shirts" in /iconic-football-shirts/shirts. Unique. It says
    /// which company a request is for, and so what can be seen (see <c>ICurrentCompany</c>); made by <c>CompanySlug</c>.
    /// </summary>
    public string Slug { get; set; } = "";
    /// <summary>Registered/legal name, when it differs from the trading name (e.g. "Acme Shirts Ltd").</summary>
    public string? LegalName { get; set; }
    /// <summary>A short line shown under the name, e.g. "Match-worn shirt specialists since 1998".</summary>
    public string? Tagline { get; set; }
    /// <summary>Company number, VAT number or similar, printed in the small print when set.</summary>
    public string? RegistrationNumber { get; set; }

    // ---- Contact details ----
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Website { get; set; }
    /// <summary>Postal address, one line per row.</summary>
    public string? Address { get; set; }

    // ---- Brand ----
    /// <summary>Main brand colour (hex, e.g. "#123D26"): headings, borders, seal, badges. Null keeps the Testimonial default.</summary>
    public string? PrimaryColor { get; set; }
    /// <summary>Second brand colour: the report cover background and supporting accents. Null keeps the default.</summary>
    public string? SecondaryColor { get; set; }
    /// <summary>The logo (PNG) as a stored file (kind <see cref="StoredFileKind.CompanyLogo"/>).</summary>
    public int? LogoFileId { get; set; }
    public DateTime? LogoUpdatedUtc { get; set; }

    /// <summary>
    /// How the company's reports and certificates are laid out and worded (JSON owned by the web app: headings,
    /// statements, what to show, fonts, paper colour...). Null means "use the defaults".
    /// </summary>
    public string? ReportTemplateJson { get; set; }
    public string? CertificateTemplateJson { get; set; }

    /// <summary>How the company's pages look: buttons, stepper and menu (JSON owned by the web app). Null is the standard look.</summary>
    public string? AppStyleJson { get; set; }

    // ---- AI ----
    /// <summary>
    /// The company's Claude (Anthropic) API key, encrypted with ASP.NET Core Data Protection (see
    /// <c>ClaudeKeys</c>). Every AI request for the company's shirts and reports uses it. Never sent
    /// to the browser.
    /// </summary>
    public string? ClaudeApiKeyProtected { get; set; }
    /// <summary>The end of the key (e.g. "…xAAA"), so people can tell which key is set without seeing it.</summary>
    public string? ClaudeApiKeyHint { get; set; }
    public DateTime? ClaudeApiKeyUpdatedUtc { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public List<CompanyMember> Members { get; set; } = [];
}
