using Wornprint.Services.Models.Auth;

namespace Wornprint.Services.Interfaces;

/// <summary>First-time setup, sign-in and the signed-in user.</summary>
public interface IAuthService
{
    /// <summary>Whether this is a new installation, with no accounts yet.</summary>
    Task<ApiSetupResponse> GetSetupAsync();

    /// <summary>Creates the first account (the admin, with a company of its own) and signs it in. Refused once any account exists.</summary>
    Task<ServiceResult<ApiMeResponse>> RegisterAsync(ApiRegisterRequest request);

    Task<ServiceResult<ApiMeResponse>> LoginAsync(ApiLoginRequest request);

    Task LogoutAsync();

    /// <summary>Changes the signed-in user's own password. Wrong guesses at the current one count towards the sign-in lockout.</summary>
    Task<ServiceResult> ChangePasswordAsync(ApiChangePasswordRequest request);

    /// <summary>The signed-in user, or Unauthorized when nobody is signed in.</summary>
    Task<ServiceResult<ApiMeResponse>> GetMeAsync();
}
