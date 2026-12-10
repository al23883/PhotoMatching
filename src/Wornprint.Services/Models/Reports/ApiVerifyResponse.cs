using Wornprint.Core.Grading;

namespace Wornprint.Services.Models.Reports;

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
    List<ApiReportIssueResponse> History);
