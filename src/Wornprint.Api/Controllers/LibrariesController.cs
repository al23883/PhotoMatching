using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Api.Mapping;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Libraries;
using Wornprint.Services.Models.SourceImages;

namespace Wornprint.Api.Controllers;

/// <summary>
/// Photo libraries. Folder uploads go in three steps so big folders go up in batches:
///   1. POST upload/start { name }          creates an empty managed library
///   2. POST {id}/files (files + "paths")   saves each photo at its relative path
///   3. POST {id}/index                     indexes it; each photo's folder name becomes its event
/// </summary>
[Authorize]
[Route("api/libraries")]
public sealed class LibrariesController(ILibraryService libraries) : ApiControllerBase
{
    [HttpGet]
    public Task<List<ApiLibrarySummaryResponse>> List() => libraries.ListAsync();

    [HttpPost]
    public async Task<ActionResult<ApiLibraryCreatedResponse>> Create(ApiCreateLibraryRequest request, CancellationToken ct) =>
        FromResult(await libraries.CreateAsync(request, ct));

    /// <summary>Multipart form: the photos and an optional "name". Creates and indexes the library in one call.</summary>
    [HttpPost("upload")]
    public async Task<ActionResult<ApiLibraryUploadedResponse>> Upload(CancellationToken ct)
    {
        var form = await Request.ReadFormAsync(ct);
        return FromResult(await libraries.UploadAsync(form.ToUploadLibraryRequest(), ct));
    }

    [HttpPost("upload/start")]
    public async Task<ActionResult<ApiLibraryStartedResponse>> StartUpload(ApiStartUploadRequest request, CancellationToken ct) =>
        FromResult(await libraries.StartUploadAsync(request, ct));

    /// <summary>Multipart form: the photos, and a "paths" value per photo with its relative path.</summary>
    [HttpPost("{id:int}/files")]
    public async Task<ActionResult<ApiLibraryFilesSavedResponse>> AddFiles(int id, CancellationToken ct)
    {
        var form = await Request.ReadFormAsync(ct);
        return FromResult(await libraries.AddFilesAsync(id, form.ToLibraryFilesRequest(), ct));
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id) => FromResult(await libraries.DeleteAsync(id));

    [HttpPost("{id:int}/index")]
    public async Task<ActionResult<ApiIndexSummaryResponse>> Index(int id, CancellationToken ct) => FromResult(await libraries.IndexAsync(id, ct));

    [HttpGet("{id:int}/images")]
    public async Task<ActionResult<List<ApiSourceImageResponse>>> ListImages(int id) => FromResult(await libraries.ListImagesAsync(id));
}
