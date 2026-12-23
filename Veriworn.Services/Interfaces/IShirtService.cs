using Veriworn.Services.Models.Features;
using Veriworn.Services.Models.ShirtImages;
using Veriworn.Services.Models.Shirts;

namespace Veriworn.Services.Interfaces;

/// <summary>Shirts in the user's companies: details, reference photos, fingerprint and hand-added features.</summary>
public interface IShirtService
{
    /// <summary>The shirts of the user's current company, newest first.</summary>
    Task<List<ApiShirtSummaryResponse>> ListAsync();

    Task<ServiceResult<ApiIdResponse>> CreateAsync(ApiShirtRequest request);

    Task<ServiceResult<ApiShirtDetailResponse>> GetAsync(int id);

    Task<ServiceResult> UpdateAsync(int id, ApiShirtRequest request);

    /// <summary>Saves who the shirt is being checked for.</summary>
    Task<ServiceResult> UpdateCustomerAsync(int id, ApiShirtCustomer customer);

    /// <summary>Deletes the shirt, its runs and its photo folder.</summary>
    Task<ServiceResult> DeleteAsync(int id);

    /// <summary>Saves reference photos for one view; returns the new photo ids.</summary>
    Task<ServiceResult<List<int>>> UploadImagesAsync(int id, ApiUploadShirtImagesRequest request);

    /// <summary>Analyses the reference photos into identifying features.</summary>
    Task<ServiceResult> BuildFingerprintAsync(int id, CancellationToken ct);

    Task<ServiceResult<ApiFeatureResponse>> AddFeatureAsync(int id, ApiFeatureRequest request);

    /// <summary>Checks the reference photos' size, sharpness and lighting, and which views are missing (no AI cost).</summary>
    Task<ServiceResult<ApiShirtPhotoCheckResponse>> CheckPhotosAsync(int id);
}
