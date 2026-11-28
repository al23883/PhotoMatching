using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.ShirtImages;

namespace Wornprint.Api.Controllers;

/// <summary>A shirt's reference photos (uploaded through <see cref="ShirtsController"/>).</summary>
[Authorize]
[Route("api/shirt-images")]
public sealed class ShirtImagesController(IShirtImageService images) : ApiControllerBase
{
    [HttpGet("{id:int}/file")]
    public async Task<ActionResult> GetFile(int id) => FromFile(await images.GetFileAsync(id));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id) => FromResult(await images.DeleteAsync(id));

    /// <summary>Makes this photo the shirt's thumbnail.</summary>
    [HttpPost("{id:int}/default")]
    public async Task<ActionResult> SetDefault(int id) => FromResult(await images.SetDefaultAsync(id));

    /// <summary>Crops and/or rotates the photo, moving every box drawn on it.</summary>
    [HttpPost("{id:int}/edit")]
    public async Task<ActionResult<ApiPhotoEditResponse>> Edit(int id, ApiPhotoEditRequest request) => FromResult(await images.EditAsync(id, request));
}
