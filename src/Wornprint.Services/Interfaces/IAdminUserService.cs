using Wornprint.Services.Models.Admin;

namespace Wornprint.Services.Interfaces;

/// <summary>Admin management of user accounts.</summary>
public interface IAdminUserService
{
    /// <summary>Every user, with their companies and activity.</summary>
    Task<List<ApiAdminUserResponse>> ListAsync();

    /// <summary>Creates an account in an existing company, or in a new company they own.</summary>
    Task<ServiceResult<ApiUserCreatedResponse>> CreateAsync(ApiCreateUserRequest request);

    /// <summary>Locks or unlocks an account. Admins can't lock themselves out.</summary>
    Task<ServiceResult> SetLockedAsync(string id, ApiLockUserRequest request);

    /// <summary>Changes name, email and admin rights. Admins can't remove their own admin rights.</summary>
    Task<ServiceResult> UpdateAsync(string id, ApiUpdateUserRequest request);

    Task<ServiceResult> ResetPasswordAsync(string id, ApiResetPasswordRequest request);

    /// <summary>Deletes an account. Admins can't delete their own.</summary>
    Task<ServiceResult> DeleteAsync(string id);
}
