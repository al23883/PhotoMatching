using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Api.Mapping;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Common;
using Wornprint.Services.Models.Features;
using Wornprint.Services.Models.Shirts;

namespace Wornprint.Api.Controllers;

[Authorize]
[Route("api/shirts")]
public sealed class ShirtsController(IShirtService shirts) : ApiControllerBase
{
    [HttpGet]
    public Task<List<ApiShirtSummaryResponse>> List() => shirts.ListAsync();

    [HttpPost]
    public async Task<ActionResult<ApiIdResponse>> Create(ApiShirtRequest request) => FromResult(await shirts.CreateAsync(request));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiShirtDetailResponse>> Get(int id) => FromResult(await shirts.GetAsync(id));

    [HttpPut("{id:int}")]
    public async Task<ActionResult> Update(int id, ApiShirtRequest request) => FromResult(await shirts.UpdateAsync(id, request));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id) => FromResult(await shirts.DeleteAsync(id));

    /// <summary>Multipart form: the photos, "view" (Front, Back, Left, Right, Collar, ClubBadge, ManufacturerLogo, Sponsor, LeftSleeve, RightSleeve) and optional "notes".</summary>
    [HttpPost("{id:int}/images")]
    public async Task<ActionResult<List<int>>> UploadImages(int id)
    {
        var form = await Request.ReadFormAsync();
        return FromResult(await shirts.UploadImagesAsync(id, form.ToUploadShirtImagesRequest()));
    }

    /// <summary>Size, sharpness and lighting of each reference photo, and which useful views are missing.</summary>
    [HttpGet("{id:int}/photo-check")]
    public async Task<ActionResult<ApiShirtPhotoCheckResponse>> CheckPhotos(int id) => FromResult(await shirts.CheckPhotosAsync(id));

    [HttpPost("{id:int}/fingerprint")]
    public async Task<ActionResult> BuildFingerprint(int id, CancellationToken ct) => FromResult(await shirts.BuildFingerprintAsync(id, ct));

    [HttpPost("{id:int}/features")]
    public async Task<ActionResult<ApiFeatureResponse>> AddFeature(int id, ApiFeatureRequest request) => FromResult(await shirts.AddFeatureAsync(id, request));
}
