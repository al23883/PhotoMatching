using Wornprint.Services.Models.SourceImages;

namespace Wornprint.Services.Interfaces;

/// <summary>Match photos in libraries, and close-ups of them (and of reference photos) for the report.</summary>
public interface ISourceImageService
{
    Task<ServiceResult<ApiFileResponse>> GetFileAsync(int id);

    /// <summary>
    /// A region of a match photo or a reference photo, in natural colour, enhanced, or as a negative (pattern-enhanced
    /// and inverted, so the fabric pattern shows as dark lines).
    /// </summary>
    Task<ServiceResult<ApiFileResponse>> CropAsync(ApiCropRequest request);
}
