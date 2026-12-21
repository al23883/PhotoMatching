namespace Veriworn.Services.Models.Admin;

/// <summary>
/// A shirt's issued report, with every version of it, newest first. ShirtTitle is null when the shirt has since been
/// deleted, and CompanyName when the company has: the audit log outlives both.
/// </summary>
public sealed record ApiAdminIssuedReportResponse(
    string Reference,
    int ShirtId,
    string? ShirtTitle,
    bool HasPhoto,
    int CompanyId,
    string? CompanyName,
    int LatestVersion,
    DateTime LastIssuedUtc,
    List<ApiAdminIssuedVersionResponse> Versions);
