using Wornprint.Services.Models.Admin;

namespace Wornprint.Services.Interfaces;

/// <summary>Admin view of every company.</summary>
public interface IAdminCompanyService
{
    Task<List<ApiAdminCompanyResponse>> ListAsync();

    /// <summary>Creates a company owned by an existing user.</summary>
    Task<ServiceResult<ApiIdResponse>> CreateAsync(ApiAdminCreateCompanyRequest request);
}
