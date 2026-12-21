using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.Core.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Reports;

namespace Veriworn.API.Controllers.Administrator;

/// <summary>
/// One version of an issued report, exactly as it was issued, including versions since replaced. Site admins only: the
/// public verify page shows the latest version and nothing older.
/// </summary>
[Authorize(Roles = Roles.Admin)]
[Route("api/admin/issued-reports/{reference}/versions/{version:int}")]
public sealed class AdminReportVersionsController(IShirtReportService reports) : BaseController
{
    [HttpGet]
    public async Task<ActionResult<ApiVerifyResponse>> Get(string reference, int version) => FromResult(await reports.VerifyAsync(reference, version));

    /// <summary>As the public verify page's photos (<see cref="VerifyController.Photo"/>), for this version.</summary>
    [HttpGet("photos/{n:int}/{side}")]
    public async Task<ActionResult> Photo(string reference, int version, int n, string side, [FromQuery] int? mark = null, [FromQuery] string? part = null) =>
        FromFile(await reports.VerifyPhotoAsync(reference, n, side, mark, part, version));

    [HttpGet("logo")]
    public async Task<ActionResult> Logo(string reference) => FromFile(await reports.VerifyLogoAsync(reference));

    [HttpGet("signature")]
    public async Task<ActionResult> Signature(string reference, int version) => FromFile(await reports.VerifySignatureAsync(reference, version));
}
