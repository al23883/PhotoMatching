using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.Core.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Admin;

namespace Veriworn.API.Controllers.Administrator;

[Authorize(Roles = Roles.Admin)]
[Route("api/admin/issued-reports")]
public sealed class AdminIssuedReportsController(IAdminIssuedReportService reports) : BaseController
{
    [HttpGet]
    public Task<List<ApiAdminIssuedReportResponse>> List() => reports.ListAsync();

    [HttpGet("{shirtId:int}/photo")]
    public async Task<ActionResult> Photo(int shirtId) => FromFile(await reports.GetPhotoAsync(shirtId));
}
