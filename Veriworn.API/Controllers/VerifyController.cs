using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Veriworn.API.Security;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Reports;

namespace Veriworn.API.Controllers;

/// <summary>
/// Public verification of issued reports: anyone with a report reference can see the grade, result and evidence photos
/// as issued (spec section 10). No sign-in; nothing about the customer is shown.
/// </summary>
[AllowAnonymous]
[Route("api/verify/{reference}")]
public sealed class VerifyController(IShirtReportService reports) : BaseController
{
    [EnableRateLimiting(RateLimits.Verify)]
    [HttpGet]
    public async Task<ActionResult<ApiVerifyResponse>> Get(string reference) => FromResult(await reports.VerifyAsync(reference));

    /// <summary>An evidence crop as issued; with mark, the crop of the customer's photo that one feature was found on;
    /// with part (x,y,w,h in thousandths of that crop), only that piece of it: the close-up of one feature.</summary>
    [HttpGet("photos/{n:int}/{side}")]
    public async Task<ActionResult> Photo(string reference, int n, string side, [FromQuery] int? mark = null, [FromQuery] string? part = null) =>
        FromFile(await reports.VerifyPhotoAsync(reference, n, side, mark, part));

    [HttpGet("logo")]
    public async Task<ActionResult> Logo(string reference) => FromFile(await reports.VerifyLogoAsync(reference));

    [HttpGet("signature")]
    public async Task<ActionResult> Signature(string reference) => FromFile(await reports.VerifySignatureAsync(reference));
}
