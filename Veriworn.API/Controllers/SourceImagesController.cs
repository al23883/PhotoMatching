using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.SourceImages;

namespace Veriworn.API.Controllers;

/// <summary>Match photos in a library.</summary>
[Route(CompanyBaseController.Prefix + "source-images")]
public sealed class SourceImagesController(ISourceImageService images) : CompanyBaseController
{
    [HttpGet("{id:int}/file")]
    public async Task<ActionResult> GetFile(int id) => FromFile(await images.GetFileAsync(id));

    /// <summary>Which side of the shirt the photo shows ({ "view": "Front" }, or null to clear it).</summary>
    [Audit(AuditArea.Libraries, "Library photo view changed", Subject = AuditSubject.SourceImage, KeepRequest = true)]
    [HttpPut("{id:int}/view")]
    public async Task<ActionResult> SetView(int id, ApiSetSourceImageViewRequest request) => FromResult(await images.SetViewAsync(id, request));
}
