using Veriworn.Services.Models.Audit;

namespace Veriworn.Services.Interfaces;

/// <summary>Records, for the audit log, the pages people open.</summary>
public interface IPageViewService
{
    Task<ServiceResult> RecordAsync(ApiPageViewRequest request);
}
