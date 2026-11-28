using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Admin;
using Wornprint.Services.Models.Common;

namespace Wornprint.Api.Controllers;

[Authorize(Roles = Roles.Admin)]
[Route("api/admin/companies")]
public sealed class AdminCompaniesController(IAdminCompanyService companies) : ApiControllerBase
{
    [HttpGet]
    public Task<List<ApiAdminCompanyResponse>> List() => companies.ListAsync();

    [HttpPost]
    public async Task<ActionResult<ApiIdResponse>> Create(ApiAdminCreateCompanyRequest request) => FromResult(await companies.CreateAsync(request));
}
