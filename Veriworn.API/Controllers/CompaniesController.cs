using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Companies;

namespace Veriworn.API.Controllers;

/// <summary>The companies the user has access to (the dashboard), and creating one (site admins only).</summary>
[Authorize]
[Route("api/companies")]
public sealed class CompaniesController(ICompanyService companies) : BaseController
{
    [HttpGet]
    public Task<List<ApiMyCompanyResponse>> ListMine() => companies.ListMineAsync();

    [HttpPost]
    public async Task<ActionResult<ApiCompanyCreatedResponse>> Create(ApiCreateCompanyRequest request) => FromResult(await companies.CreateAsync(request));
}
