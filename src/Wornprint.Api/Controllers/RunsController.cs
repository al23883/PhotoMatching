using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Api.Mapping;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Common;
using Wornprint.Services.Models.Runs;

namespace Wornprint.Api.Controllers;

/// <summary>Investigation runs and their reports.</summary>
[Authorize]
[Route("api/runs")]
public sealed class RunsController(IRunService runs) : ApiControllerBase
{
    [HttpGet]
    public Task<List<ApiRunSummaryResponse>> List([FromQuery] int? shirtId) => runs.ListAsync(shirtId);

    [HttpPost]
    public async Task<ActionResult<ApiIdResponse>> Create(ApiCreateRunRequest request) => FromResult(await runs.CreateAsync(request));

    /// <summary>Everything the run page and the printable report need, in one call.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiRunDetailResponse>> Get(int id) => FromResult(await runs.GetAsync(id));

    /// <summary>A zip of the evidence: the report, the checked photos, findings and fingerprint (CSV) and the shirt photos.</summary>
    [HttpGet("{id:int}/evidence-pack")]
    public async Task<ActionResult> GetEvidencePack(int id) => FromFile(await runs.GetEvidencePackAsync(id));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id) => FromResult(await runs.DeleteAsync(id));

    /// <summary>The report builder JSON as the web app saved it, or null.</summary>
    [HttpGet("{id:int}/builder")]
    public async Task<ActionResult> GetBuilder(int id)
    {
        var result = await runs.GetBuilderAsync(id);
        return result.Succeeded ? Content(result.Value!, "application/json") : this.ToActionResult(result.Error!);
    }

    /// <summary>Stores the request body (any JSON the web app sends) as the run's report builder.</summary>
    [HttpPut("{id:int}/builder")]
    public async Task<ActionResult> SaveBuilder(int id)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();
        return FromResult(await runs.SaveBuilderAsync(id, body));
    }

    [HttpPost("{id:int}/rewrite-report")]
    public async Task<ActionResult<ApiRewriteReportResponse>> RewriteReport(int id, CancellationToken ct) =>
        FromResult(await runs.RewriteReportAsync(id, ct));
}
