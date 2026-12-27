using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.API.Security;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Reports;

namespace Veriworn.API.Controllers;

/// <summary>A shirt's authentication report: the live draft, sign-off, and the issued report.</summary>
[Route(CompanyBaseController.Prefix + "shirts/{shirtId:int}/report")]
public sealed class ShirtReportController(IShirtReportService reports) : CompanyBaseController
{
    [HttpGet]
    public async Task<ActionResult<ApiShirtReportResponse>> Get(int shirtId) => FromResult(await reports.GetAsync(shirtId));

    [Audit(AuditArea.Reports, "Report issued", Subject = AuditSubject.Shirt, Id = "shirtId", KeepRequest = true)]
    [HttpPost("issue")]
    public async Task<ActionResult<ApiShirtReportResponse>> Issue(int shirtId, ApiIssueReportRequest request) =>
        FromResult(await reports.IssueAsync(shirtId, request with { BaseUrl = SiteAddress.Of(Request, request.BaseUrl) }));

    [Audit(AuditArea.Reports, "Report options changed", Subject = AuditSubject.Shirt, Id = "shirtId", KeepRequest = true)]
    [HttpPut("options")]
    public async Task<ActionResult<ApiShirtReportResponse>> SetOptions(int shirtId, ApiReportOptionsRequest request) =>
        FromResult(await reports.SetOptionsAsync(shirtId, request));

    [Audit(AuditArea.Reports, "Hologram location changed", Subject = AuditSubject.Shirt, Id = "shirtId", KeepRequest = true)]
    [HttpPut("hologram")]
    public async Task<ActionResult<ApiShirtReportResponse>> SetHologram(int shirtId, ApiHologramRequest request) =>
        FromResult(await reports.SetHologramAsync(shirtId, request));

    [HttpGet("signature")]
    public async Task<ActionResult> Signature(int shirtId) => FromFile(await reports.GetSignatureAsync(shirtId));

    /// <summary>One version of the report as it was issued, including ones since replaced.</summary>
    [HttpGet("versions/{version:int}")]
    public async Task<ActionResult<ApiVerifyResponse>> Version(int shirtId, int version) => FromResult(await reports.GetVersionAsync(shirtId, version));

    /// <summary>As the public verify page's photos (<see cref="VerifyController.Photo"/>), for this version.</summary>
    [HttpGet("versions/{version:int}/photos/{n:int}/{side}")]
    public async Task<ActionResult> VersionPhoto(int shirtId, int version, int n, string side, [FromQuery] int? mark = null, [FromQuery] string? part = null) =>
        FromFile(await reports.GetVersionPhotoAsync(shirtId, version, n, side, mark, part));

    [HttpGet("versions/{version:int}/signature")]
    public async Task<ActionResult> VersionSignature(int shirtId, int version) => FromFile(await reports.GetVersionSignatureAsync(shirtId, version));
}
