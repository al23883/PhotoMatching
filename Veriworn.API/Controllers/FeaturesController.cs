using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Features;

namespace Veriworn.API.Controllers;

/// <summary>A shirt's identifying features (added through <see cref="ShirtsController"/>).</summary>
[Route(CompanyBaseController.Prefix + "features")]
public sealed class FeaturesController(IFeatureService features) : CompanyBaseController
{
    [Audit(AuditArea.Shirts, "Shirt feature changed", Subject = AuditSubject.Feature, KeepRequest = true)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiFeatureResponse>> Update(int id, ApiFeatureRequest request) => FromResult(await features.UpdateAsync(id, request));

    [Audit(AuditArea.Shirts, "Shirt feature deleted", Subject = AuditSubject.Feature)]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id) => FromResult(await features.DeleteAsync(id));
}
