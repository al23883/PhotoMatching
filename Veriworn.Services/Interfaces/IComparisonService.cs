using Veriworn.Services.Models.Comparisons;

namespace Veriworn.Services.Interfaces;

/// <summary>Examiner reviews of compared photos.</summary>
public interface IComparisonService
{
    /// <summary>Records whether the examiner confirms or rejects a compared photo, with an optional note.</summary>
    Task<ServiceResult> ReviewAsync(int id, ApiReviewRequest request);

    /// <summary>Removes one detail from a compared photo (or puts it back) and re-scores the photo in code.</summary>
    Task<ServiceResult<ApiFindingReviewResponse>> ReviewFindingAsync(int id, int featureId, ApiFindingReviewRequest request);

    /// <summary>Changes a detail's words: what it is (for the whole shirt) and what was seen in this photo.</summary>
    Task<ServiceResult<ApiFindingTextResponse>> SetFindingTextAsync(int id, int featureId, ApiFindingTextRequest request);

    /// <summary>Drafts what was seen with the AI, worded to agree with the examiner's answer. Nothing is saved but its cost.</summary>
    Task<ServiceResult<ApiFindingRewriteResponse>> RewriteFindingAsync(int id, int featureId, CancellationToken ct);

    /// <summary>Sets where a detail's circle sits, on the match photo or on the shirt's own photo (a person correcting it).</summary>
    Task<ServiceResult> SetFindingBoxAsync(int id, int featureId, ApiFindingBoxRequest request);
}
