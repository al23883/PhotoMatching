using Wornprint.Services.Models.Comparisons;

namespace Wornprint.Services.Interfaces;

/// <summary>Examiner reviews of compared photos.</summary>
public interface IComparisonService
{
    /// <summary>Records whether the examiner confirms or rejects a compared photo, with an optional note.</summary>
    Task<ServiceResult> ReviewAsync(int id, ApiReviewRequest request);
}
