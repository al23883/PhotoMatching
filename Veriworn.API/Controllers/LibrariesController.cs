using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.API.Helpers;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Libraries;
using Veriworn.Services.Models.SourceImages;

namespace Veriworn.API.Controllers;

/// <summary>
/// Photo libraries. Folder uploads go in three steps so big folders go up in batches:
///   1. POST upload/start { name }          creates an empty managed library
///   2. POST {id}/files (files + "paths")   saves each photo at its relative path
///   3. POST {id}/index                     indexes it; each photo's folder name becomes its event
/// </summary>
[Route(CompanyBaseController.Prefix + "libraries")]
public sealed class LibrariesController(ILibraryService libraries) : CompanyBaseController
{
    [HttpGet]
    public Task<List<ApiLibrarySummaryResponse>> List() => libraries.ListAsync();

    [Audit(AuditArea.Libraries, "Photo library created", Subject = AuditSubject.Library, KeepRequest = true)]
    [HttpPost]
    public async Task<ActionResult<ApiLibraryCreatedResponse>> Create(ApiCreateLibraryRequest request, CancellationToken ct) =>
        FromResult(await libraries.CreateAsync(request, ct));

    /// <summary>Multipart form: the photos and an optional "name". Creates and indexes the library in one call.</summary>
    [Audit(AuditArea.Libraries, "Photo library uploaded", Subject = AuditSubject.Library)]
    [HttpPost("upload")]
    public async Task<ActionResult<ApiLibraryUploadedResponse>> Upload(CancellationToken ct)
    {
        var form = await Request.ReadFormAsync(ct);
        return FromResult(await libraries.UploadAsync(form.ToUploadLibraryRequest(), ct));
    }

    [Audit(AuditArea.Libraries, "Photo library upload started", Subject = AuditSubject.Library, KeepRequest = true)]
    [HttpPost("upload/start")]
    public async Task<ActionResult<ApiLibraryStartedResponse>> StartUpload(ApiStartUploadRequest request, CancellationToken ct) =>
        FromResult(await libraries.StartUploadAsync(request, ct));

    /// <summary>Multipart form: the photos, and a "paths" value per photo with its relative path.</summary>
    [Audit(AuditArea.Libraries, "Photos added to library", Subject = AuditSubject.Library)]
    [HttpPost("{id:int}/files")]
    public async Task<ActionResult<ApiLibraryFilesSavedResponse>> AddFiles(int id, CancellationToken ct)
    {
        var form = await Request.ReadFormAsync(ct);
        return FromResult(await libraries.AddFilesAsync(id, form.ToLibraryFilesRequest(), ct));
    }

    [Audit(AuditArea.Libraries, "Photo library deleted", Subject = AuditSubject.Library)]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id) => FromResult(await libraries.DeleteAsync(id));

    [Audit(AuditArea.Libraries, "Photo library indexed", Subject = AuditSubject.Library)]
    [HttpPost("{id:int}/index")]
    public async Task<ActionResult<ApiIndexSummaryResponse>> Index(int id, CancellationToken ct) => FromResult(await libraries.IndexAsync(id, ct));

    [HttpGet("{id:int}/images")]
    public async Task<ActionResult<List<ApiSourceImageResponse>>> ListImages(int id) => FromResult(await libraries.ListImagesAsync(id));
}
