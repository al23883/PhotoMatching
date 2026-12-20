using Microsoft.AspNetCore.Mvc;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Reports;

namespace Veriworn.API.Controllers;

/// <summary>A shirt's authentication report: the live draft, sign-off, and the issued report.</summary>
[Route(CompanyBaseController.Prefix + "shirts/{shirtId:int}/report")]
public sealed class ShirtReportController(IShirtReportService reports) : CompanyBaseController
{
    [HttpGet]
    public async Task<ActionResult<ApiShirtReportResponse>> Get(int shirtId) => FromResult(await reports.GetAsync(shirtId));

    [HttpPost("issue")]
    public async Task<ActionResult<ApiShirtReportResponse>> Issue(int shirtId, ApiIssueReportRequest request) =>
        FromResult(await reports.IssueAsync(shirtId, request));

    [HttpPut("options")]
    public async Task<ActionResult<ApiShirtReportResponse>> SetOptions(int shirtId, ApiReportOptionsRequest request) =>
        FromResult(await reports.SetOptionsAsync(shirtId, request));

    [HttpGet("signature")]
    public async Task<ActionResult> Signature(int shirtId) => FromFile(await reports.GetSignatureAsync(shirtId));
}
