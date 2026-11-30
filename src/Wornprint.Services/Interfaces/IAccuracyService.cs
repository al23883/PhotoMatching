using Wornprint.Services.Models.Accuracy;

namespace Wornprint.Services.Interfaces;

/// <summary>Measures the app's verdicts against the photos examiners have confirmed or rejected.</summary>
public interface IAccuracyService
{
    /// <summary>For the user's current company.</summary>
    Task<ApiAccuracyResponse> GetAsync();
}
