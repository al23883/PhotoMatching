using Microsoft.AspNetCore.Mvc;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Comparisons;

namespace Veriworn.API.Controllers;

/// <summary>Compared photos within a run.</summary>
[Route(CompanyBaseController.Prefix + "comparisons")]
public sealed class ComparisonsController(IComparisonService comparisons) : CompanyBaseController
{
    [HttpPut("{id:int}/review")]
    public async Task<ActionResult> Review(int id, ApiReviewRequest request) => FromResult(await comparisons.ReviewAsync(id, request));

    [HttpPut("{id:int}/findings/{featureId:int}/review")]
    public async Task<ActionResult<ApiFindingReviewResponse>> ReviewFinding(int id, int featureId, ApiFindingReviewRequest request) =>
        FromResult(await comparisons.ReviewFindingAsync(id, featureId, request));

    [HttpPut("{id:int}/findings/{featureId:int}/text")]
    public async Task<ActionResult<ApiFindingTextResponse>> SetFindingText(int id, int featureId, ApiFindingTextRequest request) =>
        FromResult(await comparisons.SetFindingTextAsync(id, featureId, request));

    /// <summary>An AI draft of the detail's text, to check and save with the text endpoint.</summary>
    [HttpPost("{id:int}/findings/{featureId:int}/rewrite")]
    public async Task<ActionResult<ApiFindingRewriteResponse>> RewriteFinding(int id, int featureId, CancellationToken ct) =>
        FromResult(await comparisons.RewriteFindingAsync(id, featureId, ct));

    [HttpPut("{id:int}/findings/{featureId:int}/box")]
    public async Task<ActionResult> SetFindingBox(int id, int featureId, ApiFindingBoxRequest request) =>
        FromResult(await comparisons.SetFindingBoxAsync(id, featureId, request));
}
