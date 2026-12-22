using Veriworn.Services.Models.Audit;
using Veriworn.Services.Models.Data;

namespace Veriworn.Services.Interfaces;

/// <summary>Reading the audit log (site admins). There is deliberately no way to change or delete an entry.</summary>
public interface IAdminAuditService
{
    Task<ApiPagedResponse<ApiAuditEventResponse>> ListAsync(ApiAuditQuery query);

    /// <summary>One entry with its developer information.</summary>
    Task<ServiceResult<ApiAuditEventDetailResponse>> GetAsync(long id);
}
