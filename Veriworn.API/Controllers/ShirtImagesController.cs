using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.ShirtImages;

namespace Veriworn.API.Controllers;

/// <summary>A shirt's reference photos (uploaded through <see cref="ShirtsController"/>).</summary>
[Route(CompanyBaseController.Prefix + "shirt-images")]
public sealed class ShirtImagesController(IShirtImageService images) : CompanyBaseController
{
    [HttpGet("{id:int}/file")]
    public async Task<ActionResult> GetFile(int id) => FromFile(await images.GetFileAsync(id));

    [Audit(AuditArea.Shirts, "Shirt photo deleted", Subject = AuditSubject.ShirtImage)]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id) => FromResult(await images.DeleteAsync(id));

    /// <summary>Makes this photo the shirt's thumbnail.</summary>
    [Audit(AuditArea.Shirts, "Main shirt photo chosen", Subject = AuditSubject.ShirtImage)]
    [HttpPost("{id:int}/default")]
    public async Task<ActionResult> SetDefault(int id) => FromResult(await images.SetDefaultAsync(id));

    /// <summary>Crops and/or rotates the photo, moving every box drawn on it.</summary>
    [Audit(AuditArea.Shirts, "Shirt photo edited", Subject = AuditSubject.ShirtImage, KeepRequest = true)]
    [HttpPost("{id:int}/edit")]
    public async Task<ActionResult<ApiPhotoEditResponse>> Edit(int id, ApiPhotoEditRequest request) => FromResult(await images.EditAsync(id, request));
}
