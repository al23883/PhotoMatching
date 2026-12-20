using Veriworn.Services.Models.AiLogs;

namespace Veriworn.Services.Interfaces;

/// <summary>
/// The AI log: every request sent to Claude and its response. It holds the full prompts, so only a company's owners
/// and admins (and site admins) can read it.
/// </summary>
public interface IAiLogService
{
    Task<ServiceResult<ApiAiLogListResponse>> ListAsync(ApiAiLogQuery query);
    Task<ServiceResult<ApiAiLogDetailResponse>> GetAsync(long id);
}
