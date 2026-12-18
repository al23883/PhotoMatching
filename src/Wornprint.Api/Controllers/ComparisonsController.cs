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

    [HttpPut("{id:int}/findings/{featureId:int}/review")]
    public async Task<ActionResult<ApiFindingReviewResponse>> ReviewFinding(int id, int featureId, ApiFindingReviewRequest request) =>
        FromResult(await comparisons.ReviewFindingAsync(id, featureId, request));

    [HttpPut("{id:int}/findings/{featureId:int}/text")]
    public async Task<ActionResult<ApiFindingTextResponse>> SetFindingText(int id, int featureId, ApiFindingTextRequest request) =>
        FromResult(await comparisons.SetFindingTextAsync(id, featureId, request));

    [HttpPut("{id:int}/findings/{featureId:int}/box")]
    public async Task<ActionResult> SetFindingBox(int id, int featureId, ApiFindingBoxRequest request) =>
        FromResult(await comparisons.SetFindingBoxAsync(id, featureId, request));
}
