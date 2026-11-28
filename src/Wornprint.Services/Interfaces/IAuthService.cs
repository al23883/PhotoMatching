using Wornprint.Services.Models.Auth;

namespace Wornprint.Services.Interfaces;

/// <summary>Sign-up, sign-in and the signed-in user.</summary>
public interface IAuthService
{
    /// <summary>Creates an account (with a company of its own), signs it in and returns it.</summary>
    Task<ServiceResult<ApiMeResponse>> RegisterAsync(ApiRegisterRequest request);

    Task<ServiceResult<ApiMeResponse>> LoginAsync(ApiLoginRequest request);

    Task LogoutAsync();

    /// <summary>The signed-in user, or Unauthorized when nobody is signed in.</summary>
    Task<ServiceResult<ApiMeResponse>> GetMeAsync();
}
