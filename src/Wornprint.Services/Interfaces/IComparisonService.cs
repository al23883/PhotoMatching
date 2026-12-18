using Wornprint.Services.Models.Comparisons;

namespace Wornprint.Services.Interfaces;

/// <summary>Examiner reviews of compared photos.</summary>
public interface IComparisonService
{
    /// <summary>Records whether the examiner confirms or rejects a compared photo, with an optional note.</summary>
    Task<ServiceResult> ReviewAsync(int id, ApiReviewRequest request);

    /// <summary>Removes one detail from a compared photo (or puts it back) and re-scores the photo in code.</summary>
    Task<ServiceResult<ApiFindingReviewResponse>> ReviewFindingAsync(int id, int featureId, ApiFindingReviewRequest request);

    /// <summary>Changes a detail's words: what it is (for the whole shirt) and what was seen in this photo.</summary>
    Task<ServiceResult<ApiFindingTextResponse>> SetFindingTextAsync(int id, int featureId, ApiFindingTextRequest request);

    /// <summary>Sets where a detail's circle sits, on the match photo or on the shirt's own photo (a person correcting it).</summary>
    Task<ServiceResult> SetFindingBoxAsync(int id, int featureId, ApiFindingBoxRequest request);
}
