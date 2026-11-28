using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;

namespace Wornprint.Api.Controllers;

/// <summary>Match photos in a library.</summary>
[Authorize]
[Route("api/source-images")]
public sealed class SourceImagesController(ISourceImageService images) : ApiControllerBase
{
    [HttpGet("{id:int}/file")]
    public async Task<ActionResult> GetFile(int id) => FromFile(await images.GetFileAsync(id));
}
