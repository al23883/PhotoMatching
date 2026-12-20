using Microsoft.AspNetCore.Mvc;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Features;

namespace Veriworn.API.Controllers;

/// <summary>A shirt's identifying features (added through <see cref="ShirtsController"/>).</summary>
[Route(CompanyBaseController.Prefix + "features")]
public sealed class FeaturesController(IFeatureService features) : CompanyBaseController
{
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiFeatureResponse>> Update(int id, ApiFeatureRequest request) => FromResult(await features.UpdateAsync(id, request));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id) => FromResult(await features.DeleteAsync(id));
}
