using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Admin;
using Veriworn.Services.Models.Common;

namespace Veriworn.API.Controllers.Administrator;

[Authorize(Roles = Roles.Admin)]
[Route("api/admin/companies")]
public sealed class AdminCompaniesController(IAdminCompanyService companies) : BaseController
{
    [HttpGet]
    public Task<List<ApiAdminCompanyResponse>> List() => companies.ListAsync();

    [Audit(AuditArea.Company, "Company created", Subject = AuditSubject.Company, KeepRequest = true)]
    [HttpPost]
    public async Task<ActionResult<ApiIdResponse>> Create(ApiAdminCreateCompanyRequest request) => FromResult(await companies.CreateAsync(request));
}
