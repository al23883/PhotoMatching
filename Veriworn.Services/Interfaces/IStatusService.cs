using Veriworn.Services.Models.Status;

namespace Veriworn.Services.Interfaces;

/// <summary>How the API is configured, and whether the user's current company has a Claude API key.</summary>
public interface IStatusService
{
    Task<ApiStatusResponse> GetAsync();
}
