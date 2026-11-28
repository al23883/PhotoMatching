using Wornprint.Services.Models.Libraries;
using Wornprint.Services.Models.SourceImages;

namespace Wornprint.Services.Interfaces;

/// <summary>
/// Photo libraries (match photography). Big folders are uploaded in three steps so they go up in batches:
/// <see cref="StartUploadAsync"/> creates an empty managed library, <see cref="AddFilesAsync"/> saves each photo at its
/// relative path (e.g. "Season 24-25/2024-05-19 Arsenal v Everton/IMG_01.jpg"), and <see cref="IndexAsync"/> indexes it,
/// with each photo's folder name becoming its event.
/// </summary>
public interface ILibraryService
{
    /// <summary>The libraries of the user's current company, by name.</summary>
    Task<List<ApiLibrarySummaryResponse>> ListAsync();

    /// <summary>Adds a library from a folder (indexed straight away) or another image source.</summary>
    Task<ServiceResult<ApiLibraryCreatedResponse>> CreateAsync(ApiCreateLibraryRequest request, CancellationToken ct);

    /// <summary>Creates a library from uploaded match photos (stored in a managed folder, then indexed like any folder).</summary>
    Task<ServiceResult<ApiLibraryUploadedResponse>> UploadAsync(ApiUploadLibraryRequest request, CancellationToken ct);

    Task<ServiceResult<ApiLibraryStartedResponse>> StartUploadAsync(ApiStartUploadRequest request, CancellationToken ct);

    Task<ServiceResult<ApiLibraryFilesSavedResponse>> AddFilesAsync(int id, ApiLibraryFilesRequest request, CancellationToken ct);

    /// <summary>Deletes the library and its runs. Only uploaded sets have their files deleted; a user's own folder is never touched.</summary>
    Task<ServiceResult> DeleteAsync(int id);

    Task<ServiceResult<ApiIndexSummaryResponse>> IndexAsync(int id, CancellationToken ct);

    /// <summary>The library's photos (first 500).</summary>
    Task<ServiceResult<List<ApiSourceImageResponse>>> ListImagesAsync(int id);
}
