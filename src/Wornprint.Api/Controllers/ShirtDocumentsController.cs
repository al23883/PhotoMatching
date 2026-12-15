using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Api.Mapping;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Files;

namespace Wornprint.Api.Controllers;

/// <summary>
/// A shirt's documents: provenance letters, signed statements, auction records and the like. They are stored in the
/// database under the shirt and its company; open one with GET /api/files/{id}.
/// </summary>
[Authorize]
[Route("api/shirts/{shirtId:int}/documents")]
public sealed class ShirtDocumentsController(IFileService files) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ApiStoredFileResponse>>> List(int shirtId) => FromResult(await files.ListShirtDocumentsAsync(shirtId));

    /// <summary>Multipart form: the documents and an optional "description".</summary>
    [HttpPost]
    public async Task<ActionResult<List<ApiStoredFileResponse>>> Upload(int shirtId)
    {
        var form = await Request.ReadFormAsync();
        return FromResult(await files.UploadShirtDocumentsAsync(shirtId, form.ToUploadShirtDocumentsRequest()));
    }

    [HttpPut("{fileId:int}")]
    public async Task<ActionResult> Update(int shirtId, int fileId, ApiUpdateDocumentRequest request) =>
        FromResult(await files.UpdateShirtDocumentAsync(shirtId, fileId, request));

    [HttpDelete("{fileId:int}")]
    public async Task<ActionResult> Delete(int shirtId, int fileId) => FromResult(await files.DeleteShirtDocumentAsync(shirtId, fileId));
}
