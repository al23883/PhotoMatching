using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Features;

namespace Wornprint.Api.Controllers;

/// <summary>A shirt's identifying features (added through <see cref="ShirtsController"/>).</summary>
[Authorize]
[Route("api/features")]
public sealed class FeaturesController(IFeatureService features) : ApiControllerBase
{
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiFeatureResponse>> Update(int id, ApiFeatureRequest request) => FromResult(await features.UpdateAsync(id, request));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id) => FromResult(await features.DeleteAsync(id));
}
