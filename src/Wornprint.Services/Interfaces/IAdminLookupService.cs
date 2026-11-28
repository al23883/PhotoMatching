using Wornprint.Services.Models.Admin;

namespace Wornprint.Services.Interfaces;

/// <summary>Admin management of dropdown values (clubs, kit types, manufacturers).</summary>
public interface IAdminLookupService
{
    /// <summary>Every value, with how many shirts use it.</summary>
    Task<List<ApiAdminLookupResponse>> ListAsync();

    /// <summary>Adds a value at the end of its list.</summary>
    Task<ServiceResult<ApiIdResponse>> CreateAsync(ApiLookupItemRequest request);

    Task<ServiceResult> UpdateAsync(int id, ApiLookupItemRequest request);

    Task<ServiceResult> DeleteAsync(int id);
}
