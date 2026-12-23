using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.API.Helpers;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Common;
using Veriworn.Services.Models.Features;
using Veriworn.Services.Models.Shirts;

namespace Veriworn.API.Controllers;

[Route(CompanyBaseController.Prefix + "shirts")]
public sealed class ShirtsController(IShirtService shirts) : CompanyBaseController
{
    [HttpGet]
    public Task<List<ApiShirtSummaryResponse>> List() => shirts.ListAsync();

    [Audit(AuditArea.Shirts, "Shirt created", Subject = AuditSubject.Shirt, KeepRequest = true)]
    [HttpPost]
    public async Task<ActionResult<ApiIdResponse>> Create(ApiShirtRequest request) => FromResult(await shirts.CreateAsync(request));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiShirtDetailResponse>> Get(int id) => FromResult(await shirts.GetAsync(id));

    [Audit(AuditArea.Shirts, "Shirt details changed", Subject = AuditSubject.Shirt, KeepRequest = true)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult> Update(int id, ApiShirtRequest request) => FromResult(await shirts.UpdateAsync(id, request));

    /// <summary>The request isn't kept in the audit log: it's the customer's personal details.</summary>
    [Audit(AuditArea.Shirts, "Customer details changed", Subject = AuditSubject.Shirt)]
    [HttpPut("{id:int}/customer")]
    public async Task<ActionResult> UpdateCustomer(int id, ApiShirtCustomer customer) => FromResult(await shirts.UpdateCustomerAsync(id, customer));

    [Audit(AuditArea.Shirts, "Shirt deleted", Subject = AuditSubject.Shirt)]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id) => FromResult(await shirts.DeleteAsync(id));

    /// <summary>Multipart form: the photos, "view" (Front, Back, Left, Right, Collar, ClubBadge, ManufacturerLogo, Sponsor, LeftSleeve, RightSleeve) and optional "notes".</summary>
    [Audit(AuditArea.Shirts, "Shirt photos uploaded", Subject = AuditSubject.Shirt)]
    [HttpPost("{id:int}/images")]
    public async Task<ActionResult<List<int>>> UploadImages(int id)
    {
        var form = await Request.ReadFormAsync();
        return FromResult(await shirts.UploadImagesAsync(id, form.ToUploadShirtImagesRequest()));
    }

    /// <summary>Size, sharpness and lighting of each reference photo, and which useful views are missing.</summary>
    [HttpGet("{id:int}/photo-check")]
    public async Task<ActionResult<ApiShirtPhotoCheckResponse>> CheckPhotos(int id) => FromResult(await shirts.CheckPhotosAsync(id));

    [Audit(AuditArea.Analysis, "Shirt analysed", Subject = AuditSubject.Shirt)]
    [HttpPost("{id:int}/fingerprint")]
    public async Task<ActionResult> BuildFingerprint(int id, CancellationToken ct) => FromResult(await shirts.BuildFingerprintAsync(id, ct));

    [Audit(AuditArea.Shirts, "Shirt feature added", Subject = AuditSubject.Shirt, KeepRequest = true)]
    [HttpPost("{id:int}/features")]
    public async Task<ActionResult<ApiFeatureResponse>> AddFeature(int id, ApiFeatureRequest request) => FromResult(await shirts.AddFeatureAsync(id, request));
}
