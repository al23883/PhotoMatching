using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Admin;

namespace Wornprint.Api.Controllers;

[Authorize(Roles = Roles.Admin)]
[Route("api/admin/overview")]
public sealed class AdminOverviewController(IAdminOverviewService overview) : ApiControllerBase
{
    [HttpGet]
    public Task<ApiAdminOverviewResponse> Get() => overview.GetAsync();
}
