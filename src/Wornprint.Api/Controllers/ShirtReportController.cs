using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Reports;

namespace Wornprint.Api.Controllers;

/// <summary>A shirt's authentication report: the live draft, sign-off, and the issued report.</summary>
[Authorize]
[Route("api/shirts/{shirtId:int}/report")]
public sealed class ShirtReportController(IShirtReportService reports) : ApiControllerBase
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
