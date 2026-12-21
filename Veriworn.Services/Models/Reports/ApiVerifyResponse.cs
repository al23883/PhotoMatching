using Veriworn.Services.Grading;

namespace Veriworn.Services.Models.Reports;

/// <summary>
/// The public verification of an issued report: what anyone holding the reference may see. Only issued reports are
/// visible, and only as issued; nothing about the customer is included.
/// </summary>
public sealed record ApiVerifyResponse(
    string Reference,
    string CompanyName,
    bool CompanyHasLogo,
    GradingReport Report,
    DateTime IssuedUtc,
    int Issue,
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
    // False for an old version whose signature image wasn't kept.
    bool HasSignature = true);
