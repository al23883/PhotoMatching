using Veriworn.Services.Models.Admin;

namespace Veriworn.Services.Interfaces;

/// <summary>Site-wide counts for the admin dashboard.</summary>
public interface IAdminOverviewService
{
    Task<ApiAdminOverviewResponse> GetAsync();
}
