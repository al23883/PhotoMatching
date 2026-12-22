using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.Core.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Audit;
using Veriworn.Services.Models.Data;

namespace Veriworn.API.Controllers.Administrator;

/// <summary>What people have been doing on the site. Read only.</summary>
[Authorize(Roles = Roles.Admin)]
[Route("api/admin/audit-log")]
public sealed class AdminAuditLogController(IAdminAuditService audit) : BaseController
{
    [HttpGet]
    public Task<ApiPagedResponse<ApiAuditEventResponse>> List([FromQuery] ApiAuditQuery query) => audit.ListAsync(query);

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiAuditEventDetailResponse>> Get(long id) => FromResult(await audit.GetAsync(id));
}
