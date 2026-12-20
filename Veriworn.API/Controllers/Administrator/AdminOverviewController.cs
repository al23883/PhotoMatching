using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.Core.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Admin;

namespace Veriworn.API.Controllers.Administrator;

[Authorize(Roles = Roles.Admin)]
[Route("api/admin/overview")]
public sealed class AdminOverviewController(IAdminOverviewService overview) : BaseController
{
    [HttpGet]
    public Task<ApiAdminOverviewResponse> Get() => overview.GetAsync();
}
