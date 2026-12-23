using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.API.Helpers;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Files;

namespace Veriworn.API.Controllers;

/// <summary>
/// A shirt's documents: provenance letters, signed statements, auction records and the like. They are stored in the
/// database under the shirt and its company; open one with GET /api/files/{id}.
/// </summary>
[Route(CompanyBaseController.Prefix + "shirts/{shirtId:int}/documents")]
public sealed class ShirtDocumentsController(IFileService files) : CompanyBaseController
{
    [HttpGet]
    public async Task<ActionResult<List<ApiStoredFileResponse>>> List(int shirtId) => FromResult(await files.ListShirtDocumentsAsync(shirtId));

    /// <summary>Multipart form: the documents and an optional "description".</summary>
    [Audit(AuditArea.Shirts, "Supporting documents added", Subject = AuditSubject.Shirt, Id = "shirtId")]
    [HttpPost]
    public async Task<ActionResult<List<ApiStoredFileResponse>>> Upload(int shirtId)
    {
        var form = await Request.ReadFormAsync();
        return FromResult(await files.UploadShirtDocumentsAsync(shirtId, form.ToUploadShirtDocumentsRequest()));
    }

    /// <summary>Multipart form: photos for the report of a shirt graded by hand.</summary>
    [Audit(AuditArea.Shirts, "Report photos added", Subject = AuditSubject.Shirt, Id = "shirtId")]
    [HttpPost("report-photos")]
    public async Task<ActionResult<List<ApiStoredFileResponse>>> UploadReportPhotos(int shirtId)
    {
        var form = await Request.ReadFormAsync();
        return FromResult(await files.UploadReportPhotosAsync(shirtId, form.ToUploadShirtDocumentsRequest()));
    }

    [Audit(AuditArea.Shirts, "Supporting document changed", Subject = AuditSubject.Shirt, Id = "shirtId", KeepRequest = true)]
    [HttpPut("{fileId:int}")]
    public async Task<ActionResult> Update(int shirtId, int fileId, ApiUpdateDocumentRequest request) =>
        FromResult(await files.UpdateShirtDocumentAsync(shirtId, fileId, request));

    [Audit(AuditArea.Shirts, "Supporting document deleted", Subject = AuditSubject.Shirt, Id = "shirtId")]
    [HttpDelete("{fileId:int}")]
    public async Task<ActionResult> Delete(int shirtId, int fileId) => FromResult(await files.DeleteShirtDocumentAsync(shirtId, fileId));
}
