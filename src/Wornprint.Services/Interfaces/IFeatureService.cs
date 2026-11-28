using Wornprint.Services.Models.Features;

namespace Wornprint.Services.Interfaces;

/// <summary>Editing and removing a shirt's identifying features.</summary>
public interface IFeatureService
{
    Task<ServiceResult<ApiFeatureResponse>> UpdateAsync(int id, ApiFeatureRequest request);

    /// <summary>Removes the feature; findings that referenced it keep their text but lose the link.</summary>
    Task<ServiceResult> DeleteAsync(int id);
}
