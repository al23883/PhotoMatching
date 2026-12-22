using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Audit;

namespace Veriworn.API.Controllers;

/// <summary>The pages signed-in people open, reported by the web app for the audit log. Not part of a company: some pages aren't.</summary>
[Authorize]
[Route("api/page-views")]
public sealed class PageViewsController(IPageViewService pageViews) : BaseController
{
    [Audit(AuditArea.PageViews, "Page viewed")]
    [HttpPost]
    public async Task<ActionResult> Record(ApiPageViewRequest request) => FromResult(await pageViews.RecordAsync(request));
}
