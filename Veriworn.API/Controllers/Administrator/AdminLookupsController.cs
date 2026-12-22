using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Admin;
using Veriworn.Services.Models.Common;

namespace Veriworn.API.Controllers.Administrator;

/// <summary>Admin management of dropdown values.</summary>
[Authorize(Roles = Roles.Admin)]
[Route("api/admin/lookups")]
public sealed class AdminLookupsController(IAdminLookupService lookups) : BaseController
{
    [HttpGet]
    public Task<List<ApiAdminLookupResponse>> List() => lookups.ListAsync();

    [Audit(AuditArea.ReferenceData, "Dropdown value added", Subject = AuditSubject.Lookup, KeepRequest = true)]
    [HttpPost]
    public async Task<ActionResult<ApiIdResponse>> Create(ApiLookupItemRequest request) => FromResult(await lookups.CreateAsync(request));

    [Audit(AuditArea.ReferenceData, "Dropdown value changed", Subject = AuditSubject.Lookup, KeepRequest = true)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult> Update(int id, ApiLookupItemRequest request) => FromResult(await lookups.UpdateAsync(id, request));

    [Audit(AuditArea.ReferenceData, "Dropdown value deleted", Subject = AuditSubject.Lookup)]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id) => FromResult(await lookups.DeleteAsync(id));
}
