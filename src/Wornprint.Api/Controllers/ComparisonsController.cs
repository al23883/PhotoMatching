using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Comparisons;

namespace Wornprint.Api.Controllers;

/// <summary>Compared photos within a run.</summary>
[Authorize]
[Route("api/comparisons")]
public sealed class ComparisonsController(IComparisonService comparisons) : ApiControllerBase
{
    [HttpPut("{id:int}/review")]
    public async Task<ActionResult> Review(int id, ApiReviewRequest request) => FromResult(await comparisons.ReviewAsync(id, request));
}
