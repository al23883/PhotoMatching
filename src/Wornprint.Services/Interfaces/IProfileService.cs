using Wornprint.Services.Models.Profile;

namespace Wornprint.Services.Interfaces;

/// <summary>
/// The signed-in user's own profile: their name, their saved signatures (several are allowed, one is the default),
/// and whether new reports are signed automatically. Logos and branding belong to the company (see ICompanyService).
/// </summary>
public interface IProfileService
{
    Task<ApiProfileResponse> GetAsync();

    Task<ApiProfileResponse> UpdateAsync(ApiUpdateProfileRequest request);

    Task<ServiceResult<ApiFileResponse>> GetSignatureFileAsync(int id);

    Task<ServiceResult<ApiProfileResponse>> AddSignatureAsync(ApiAddSignatureRequest request);

    Task<ServiceResult<ApiProfileResponse>> UpdateSignatureAsync(int id, ApiUpdateSignatureRequest request);

    /// <summary>Removes a signature; removing the default makes the newest remaining one the default.</summary>
    Task<ServiceResult<ApiProfileResponse>> DeleteSignatureAsync(int id);
}
