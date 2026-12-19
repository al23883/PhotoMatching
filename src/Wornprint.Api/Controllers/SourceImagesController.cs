using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.SourceImages;

namespace Wornprint.Api.Controllers;

/// <summary>Match photos in a library.</summary>
[Authorize]
[Route("api/source-images")]
public sealed class SourceImagesController(ISourceImageService images) : ApiControllerBase
{
    [HttpGet("{id:int}/file")]
    public async Task<ActionResult> GetFile(int id) => FromFile(await images.GetFileAsync(id));

    /// <summary>Which side of the shirt the photo shows ({ "view": "Front" }, or null to clear it).</summary>
    [HttpPut("{id:int}/view")]
    public async Task<ActionResult> SetView(int id, ApiSetSourceImageViewRequest request) => FromResult(await images.SetViewAsync(id, request));
}
