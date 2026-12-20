using Veriworn.Services.Models.Accuracy;

namespace Veriworn.Services.Interfaces;

/// <summary>Measures the app's verdicts against the photos examiners have confirmed or rejected.</summary>
public interface IAccuracyService
{
    /// <summary>For the user's current company.</summary>
    Task<ApiAccuracyResponse> GetAsync();
}
