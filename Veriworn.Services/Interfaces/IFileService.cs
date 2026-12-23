using Veriworn.Services.Models.Files;

namespace Veriworn.Services.Interfaces;

/// <summary>
/// The one service every stored file (photo, document, logo, signature) is sent back through. Other services decide
/// which file a request is for; this one fetches it from the database and turns it into a response.
/// </summary>
public interface IFileService
{
    /// <summary>
    /// Any stored file, if the signed-in user may see it: a member of the file's company, or the person a personal
    /// file (a signature) belongs to.
    /// </summary>
    Task<ServiceResult<ApiFileResponse>> GetAsync(int id, bool download = false);

    /// <summary>A stored file the caller has already checked access to (a report's logo on the public verify page, say).</summary>
    Task<ServiceResult<ApiFileResponse>> SendAsync(int? id, bool noCache = false);

    Task<ServiceResult<List<ApiStoredFileResponse>>> ListShirtDocumentsAsync(int shirtId);
    Task<ServiceResult<List<ApiStoredFileResponse>>> UploadShirtDocumentsAsync(int shirtId, ApiUploadShirtDocumentsRequest request);
    /// <summary>Photos for the report of a shirt graded by hand. Returns the new ones; they are in the report once they are in the grading answers.</summary>
    Task<ServiceResult<List<ApiStoredFileResponse>>> UploadReportPhotosAsync(int shirtId, ApiUploadShirtDocumentsRequest request);
    Task<ServiceResult> UpdateShirtDocumentAsync(int shirtId, int fileId, ApiUpdateDocumentRequest request);
    Task<ServiceResult> DeleteShirtDocumentAsync(int shirtId, int fileId);
}
