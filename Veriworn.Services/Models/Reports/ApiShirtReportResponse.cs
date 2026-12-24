using Veriworn.Services.Grading;

namespace Veriworn.Services.Models.Reports;

/// <summary>
/// A shirt's report: the live draft (always built from the current answers and photos) and, once signed off, the
/// issued report exactly as issued. Blockers say why it can't be issued yet; ReviewReasons need a reviewer's decision.
/// </summary>
public sealed record ApiShirtReportResponse(
    int ShirtId,
    string ShirtTitle,
    int CompanyId,
    string CompanyName,
    bool CompanyHasLogo,
    GradingReport Draft,
    GradingReport? Issued,
    string? Reference,
    DateTime? IssuedUtc,
    int Issue,
    string? SignerName,
    string? SignerRole,
    bool HasSignature,
    string? ReviewNote,
    bool DraftDiffersFromIssued,
    List<string> Blockers,
    List<string> ReviewReasons,
    List<ApiReportIssueResponse> History,
    // The company's brand for the report: its colours and its report template (fonts), as on Company Settings.
    string? CompanyPrimaryColor = null,
    string? CompanySecondaryColor = null,
    string? CompanyReportTemplate = null,
    // The partner's contact details and certificate template, for the report's questions box and the certificate.
    string? CompanyWebsite = null,
    string? CompanyPhone = null,
    string? CompanyEmail = null,
    string? CompanyLegalName = null,
    string? CompanyCertificateTemplate = null,
    // Where the hologram goes on the shirt, and whether it still has to be filled in before the report can be issued.
    string? HologramLocation = null,
    bool HologramMissing = false);
