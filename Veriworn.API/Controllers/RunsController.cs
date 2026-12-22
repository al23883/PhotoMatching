using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.API.Helpers;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Common;
using Veriworn.Services.Models.Runs;

namespace Veriworn.API.Controllers;

/// <summary>Investigation runs and their reports.</summary>
[Route(CompanyBaseController.Prefix + "runs")]
public sealed class RunsController(IRunService runs) : CompanyBaseController
{
    [HttpGet]
    public Task<List<ApiRunSummaryResponse>> List([FromQuery] int? shirtId) => runs.ListAsync(shirtId);

    [Audit(AuditArea.Analysis, "Analysis started", Subject = AuditSubject.Run, KeepRequest = true)]
    [HttpPost]
    public async Task<ActionResult<ApiIdResponse>> Create(ApiCreateRunRequest request) => FromResult(await runs.CreateAsync(request));

    /// <summary>Everything the run page and the printable report need, in one call.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiRunDetailResponse>> Get(int id) => FromResult(await runs.GetAsync(id));

    /// <summary>A zip of the evidence: the report, the checked photos, findings and fingerprint (CSV) and the shirt photos.</summary>
    [Audit(AuditArea.Reports, "Evidence pack downloaded", Subject = AuditSubject.Run)]
    [HttpGet("{id:int}/evidence-pack")]
    public async Task<ActionResult> GetEvidencePack(int id) => FromFile(await runs.GetEvidencePackAsync(id));

    [Audit(AuditArea.Analysis, "Analysis deleted", Subject = AuditSubject.Run)]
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
    [Audit(AuditArea.Reports, "Report builder saved", Subject = AuditSubject.Run)]
    [HttpPut("{id:int}/builder")]
    public async Task<ActionResult> SaveBuilder(int id)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();
        return FromResult(await runs.SaveBuilderAsync(id, body));
    }

    [Audit(AuditArea.Reports, "Report text rewritten by AI", Subject = AuditSubject.Run)]
    [HttpPost("{id:int}/rewrite-report")]
    public async Task<ActionResult<ApiRewriteReportResponse>> RewriteReport(int id, CancellationToken ct) =>
        FromResult(await runs.RewriteReportAsync(id, ct));
}
