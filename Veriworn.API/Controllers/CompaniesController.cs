using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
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

    [Audit(AuditArea.Company, "Company created", Subject = AuditSubject.Company, KeepRequest = true)]
    [HttpPost]
    public async Task<ActionResult<ApiCompanyCreatedResponse>> Create(ApiCreateCompanyRequest request) => FromResult(await companies.CreateAsync(request));
}
