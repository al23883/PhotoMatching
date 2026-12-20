using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Auth;

namespace Veriworn.API.Controllers;

[Route("api/auth")]
public sealed class AuthController(IAuthService auth) : BaseController
{
    [HttpGet("setup")]
    public Task<ApiSetupResponse> Setup() => auth.GetSetupAsync();

    [HttpPost("register")]
    public async Task<ActionResult<ApiMeResponse>> Register(ApiRegisterRequest request) => FromResult(await auth.RegisterAsync(request));

    [HttpPost("login")]
    public async Task<ActionResult<ApiMeResponse>> Login(ApiLoginRequest request) => FromResult(await auth.LoginAsync(request));

    [HttpPost("logout")]
    public async Task<ActionResult> Logout()
    {
        await auth.LogoutAsync();
        return NoContent();
    }

    [Authorize]
    [HttpPost("password")]
    public async Task<ActionResult> ChangePassword(ApiChangePasswordRequest request) => FromResult(await auth.ChangePasswordAsync(request));

    [HttpGet("me")]
    public async Task<ActionResult<ApiMeResponse>> Me() => FromResult(await auth.GetMeAsync());
}
