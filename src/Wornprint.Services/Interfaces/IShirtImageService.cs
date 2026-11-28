using Wornprint.Services.Models.ShirtImages;

namespace Wornprint.Services.Interfaces;

/// <summary>A shirt's reference photos.</summary>
public interface IShirtImageService
{
    /// <summary>The photo file. A photo can be cropped in place, so it is sent with an ETag that changes with every edit.</summary>
    Task<ServiceResult<ApiFileResponse>> GetFileAsync(int id);

    /// <summary>Deletes the photo; features located on it lose their highlight box.</summary>
    Task<ServiceResult> DeleteAsync(int id);

    /// <summary>Makes this photo the shirt's thumbnail (the shirts list and grid show it). Only one per shirt.</summary>
    Task<ServiceResult> SetDefaultAsync(int id);

    /// <summary>
    /// Crops (and/or rotates) a photo that's already uploaded. Everything that points at a place on the photo is moved
    /// with it: each detail's box, and the shirt's logo/crest/sponsor landmarks when they were found on this photo.
    /// Details cut out of the photo lose their box. The untouched original is kept in an "originals" folder.
    /// </summary>
    Task<ServiceResult<ApiPhotoEditResponse>> EditAsync(int id, ApiPhotoEditRequest request);
}
