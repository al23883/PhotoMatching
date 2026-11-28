using Wornprint.Services.Models.Admin;

namespace Wornprint.Services.Interfaces;

/// <summary>Site-wide counts for the admin dashboard.</summary>
public interface IAdminOverviewService
{
    Task<ApiAdminOverviewResponse> GetAsync();
}
