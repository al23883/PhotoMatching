using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;

namespace Wornprint.Api.Controllers;

/// <summary>Any stored file (photo, document, logo, signature) the signed-in user may see.</summary>
[Authorize]
[Route("api/files")]
public sealed class FilesController(IFileService files) : ApiControllerBase
{
    /// <summary>The file; with ?download=true it is sent as a download under its own name.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult> Get(int id, [FromQuery] bool download = false) => FromFile(await files.GetAsync(id, download));
}
