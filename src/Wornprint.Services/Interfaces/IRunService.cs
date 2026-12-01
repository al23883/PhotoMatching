using Wornprint.Services.Models.Common;
using Wornprint.Services.Models.Runs;

namespace Wornprint.Services.Interfaces;

/// <summary>Investigation runs (a shirt checked against a photo library) and their reports.</summary>
public interface IRunService
{
    /// <summary>The latest 100 runs of the user's current company.</summary>
    Task<List<ApiRunSummaryResponse>> ListAsync(int? shirtId = null);

    /// <summary>Queues a run. The shirt and the library must belong to the same one of the user's companies.</summary>
    Task<ServiceResult<ApiIdResponse>> CreateAsync(ApiCreateRunRequest request);

    /// <summary>Everything the run page and the printable report need.</summary>
    Task<ServiceResult<ApiRunDetailResponse>> GetAsync(int id);

    /// <summary>
    /// The report builder: the user's chosen items, edited wording, provenance and signature for the final report, as
    /// raw JSON ("null" when nothing is saved yet). The JSON is owned by the web app; the API just stores it per run.
    /// </summary>
    Task<ServiceResult<string>> GetBuilderAsync(int id);

    Task<ServiceResult> SaveBuilderAsync(int id, string json);

    /// <summary>
    /// Rewrites a finished report from its existing comparisons (one AI call): gives older reports the current bullet
    /// points and wording without scanning or comparing anything again.
    /// </summary>
    Task<ServiceResult<ApiRewriteReportResponse>> RewriteReportAsync(int id, CancellationToken ct);

    /// <summary>
    /// A zip of the evidence behind a finished run: the report, every compared photo with its verdict and findings
    /// (CSV), the shirt's fingerprint and its reference photos. For buyers, auction houses or an independent expert.
    /// </summary>
    Task<ServiceResult<ApiFileResponse>> GetEvidencePackAsync(int id);

    /// <summary>Deletes a finished (or failed) run.</summary>
    Task<ServiceResult> DeleteAsync(int id);
}
