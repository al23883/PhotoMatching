using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Comparisons;

namespace Veriworn.API.Controllers;

/// <summary>Compared photos within a run.</summary>
[Route(CompanyBaseController.Prefix + "comparisons")]
public sealed class ComparisonsController(IComparisonService comparisons) : CompanyBaseController
{
    [Audit(AuditArea.Analysis, "Photo match reviewed", Subject = AuditSubject.Comparison, KeepRequest = true)]
    [HttpPut("{id:int}/review")]
    public async Task<ActionResult> Review(int id, ApiReviewRequest request) => FromResult(await comparisons.ReviewAsync(id, request));

    [Audit(AuditArea.Analysis, "Photo detail reviewed", Subject = AuditSubject.Comparison, KeepRequest = true)]
    [HttpPut("{id:int}/findings/{featureId:int}/review")]
    public async Task<ActionResult<ApiFindingReviewResponse>> ReviewFinding(int id, int featureId, ApiFindingReviewRequest request) =>
        FromResult(await comparisons.ReviewFindingAsync(id, featureId, request));

    [Audit(AuditArea.Analysis, "Photo detail text changed", Subject = AuditSubject.Comparison, KeepRequest = true)]
    [HttpPut("{id:int}/findings/{featureId:int}/text")]
    public async Task<ActionResult<ApiFindingTextResponse>> SetFindingText(int id, int featureId, ApiFindingTextRequest request) =>
        FromResult(await comparisons.SetFindingTextAsync(id, featureId, request));

    /// <summary>An AI draft of the detail's text, to check and save with the text endpoint.</summary>
    [Audit(AuditArea.Analysis, "Photo detail text drafted by AI", Subject = AuditSubject.Comparison)]
    [HttpPost("{id:int}/findings/{featureId:int}/rewrite")]
    public async Task<ActionResult<ApiFindingRewriteResponse>> RewriteFinding(int id, int featureId, CancellationToken ct) =>
        FromResult(await comparisons.RewriteFindingAsync(id, featureId, ct));

    [Audit(AuditArea.Analysis, "Photo detail circle moved", Subject = AuditSubject.Comparison, KeepRequest = true)]
    [HttpPut("{id:int}/findings/{featureId:int}/box")]
    public async Task<ActionResult> SetFindingBox(int id, int featureId, ApiFindingBoxRequest request) =>
        FromResult(await comparisons.SetFindingBoxAsync(id, featureId, request));
}
