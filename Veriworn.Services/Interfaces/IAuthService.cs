using Veriworn.Services.Models.Auth;

namespace Veriworn.Services.Interfaces;

/// <summary>First-time setup, sign-in and the signed-in user.</summary>
public interface IAuthService
{
    /// <summary>Whether this is a new installation, with no accounts yet.</summary>
    Task<ApiSetupResponse> GetSetupAsync();

    /// <summary>Creates the first account (the admin, with a company of its own) and signs it in. Refused once any account exists.</summary>
    Task<ServiceResult<ApiMeResponse>> RegisterAsync(ApiRegisterRequest request);

    Task<ServiceResult<ApiMeResponse>> LoginAsync(ApiLoginRequest request);

    /// <summary>The id of the account with this email, or null. For the audit log of failed sign-ins: never tell the person which it was.</summary>
    Task<string?> FindUserIdAsync(string? email);

    Task LogoutAsync();

    /// <summary>Changes the signed-in user's own password. Wrong guesses at the current one count towards the sign-in lockout.</summary>
    Task<ServiceResult> ChangePasswordAsync(ApiChangePasswordRequest request);

    /// <summary>The signed-in user, or Unauthorized when nobody is signed in.</summary>
    Task<ServiceResult<ApiMeResponse>> GetMeAsync();
}
