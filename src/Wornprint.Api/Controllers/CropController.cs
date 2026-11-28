using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.SourceImages;

namespace Wornprint.Api.Controllers;

/// <summary>
/// Close-ups for the report: a region of a match photo ("source") or a reference photo ("shirt"), in natural colour,
/// enhanced, or as a negative (pattern-enhanced and inverted, so the fabric pattern shows as dark lines).
/// </summary>
[Authorize]
[Route("api/crop")]
public sealed class CropController(ISourceImageService images) : ApiControllerBase
{
    /// <param name="kind">"source" or "shirt".</param>
    /// <param name="id">The photo id.</param>
    /// <param name="box">x,y,w,h in thousandths of the photo.</param>
    /// <param name="mode">"enhanced", "negative", or empty for natural colour.</param>
    [HttpGet]
    public async Task<ActionResult> Get([FromQuery] string? kind, [FromQuery] int id, [FromQuery] string? box, [FromQuery] string? mode) =>
        FromFile(await images.CropAsync(new ApiCropRequest(kind, id, box, mode)));
}
