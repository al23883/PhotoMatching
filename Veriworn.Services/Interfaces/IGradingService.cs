using Veriworn.Services.Grading;
using Veriworn.Services.Models.Grading;

namespace Veriworn.Services.Interfaces;

/// <summary>
/// Grading a shirt under the fixed rules of the grading spec: the examiner's answers plus the photo-match results of a
/// run give the grade. Nothing here is scored freely; see <see cref="GradeEngine"/>.
/// </summary>
public interface IGradingService
{
    /// <summary>The saved answers (empty when none yet) and the grade they give with the current photo-match results.</summary>
    Task<ServiceResult<ApiGradingResponse>> GetAsync(int shirtId);

    /// <summary>Saves the answers and returns the recalculated grade.</summary>
    Task<ServiceResult<ApiGradingResponse>> SaveAsync(int shirtId, ApiGradingRequest request);
}
