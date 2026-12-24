using Veriworn.Services.Models.Reports;

namespace Veriworn.Services.Interfaces;

/// <summary>
/// The shirt's authentication report (grading spec section 5): a fixed template filled only from the grade and its
/// evidence, signed off by a named person before it is issued, then frozen. Re-grades re-issue under the same reference.
/// </summary>
public interface IShirtReportService
{
    Task<ServiceResult<ApiShirtReportResponse>> GetAsync(int shirtId);

    /// <summary>Signs off and issues the current draft. A re-issue keeps the same reference and adds to the history.</summary>
    Task<ServiceResult<ApiShirtReportResponse>> IssueAsync(int shirtId, ApiIssueReportRequest request);

    /// <summary>How the report shows its matched photos (the photos, or a link to each) and the links entered for them.</summary>
    Task<ServiceResult<ApiShirtReportResponse>> SetOptionsAsync(int shirtId, ApiReportOptionsRequest request);

    /// <summary>Where the hologram goes on the shirt: needed before the report and certificate can be issued.</summary>
    Task<ServiceResult<ApiShirtReportResponse>> SetHologramAsync(int shirtId, ApiHologramRequest request);

    /// <summary>The signature image as it was signed on the issued report.</summary>
    Task<ServiceResult<ApiFileResponse>> GetSignatureAsync(int shirtId);

    // ---- one version of the shirt's report as it was issued, including replaced ones (for the shirt's own company) ----

    Task<ServiceResult<ApiVerifyResponse>> GetVersionAsync(int shirtId, int version);

    /// <summary>An evidence image of that version, as <see cref="VerifyPhotoAsync"/>.</summary>
    Task<ServiceResult<ApiFileResponse>> GetVersionPhotoAsync(int shirtId, int version, int n, string side, int? mark = null, string? part = null);

    Task<ServiceResult<ApiFileResponse>> GetVersionSignatureAsync(int shirtId, int version);

    // ---- public verification (no sign-in): always the latest version. Only Administration and the shirt's own company
    //      (above) can open an older one. ----

    /// <summary>The issued report for a reference, as anyone may see it.</summary>
    Task<ServiceResult<ApiVerifyResponse>> VerifyAsync(string reference, int? version = null);

    /// <summary>An evidence image of an issued report: photo n (0-based), side "shirt" or "match", cropped as issued.</summary>
    Task<ServiceResult<ApiFileResponse>> VerifyPhotoAsync(string reference, int n, string side, int? mark = null, string? part = null, int? version = null);

    Task<ServiceResult<ApiFileResponse>> VerifyLogoAsync(string reference);

    Task<ServiceResult<ApiFileResponse>> VerifySignatureAsync(string reference, int? version = null);
}
