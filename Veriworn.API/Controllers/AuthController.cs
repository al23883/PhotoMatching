using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Veriworn.API.Filters;
using Veriworn.API.Security;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Auth;

namespace Veriworn.API.Controllers;

[Route("api/auth")]
public sealed class AuthController(IAuthService auth) : BaseController
{
    [HttpGet("setup")]
    public Task<ApiSetupResponse> Setup() => auth.GetSetupAsync();

    [Audit(AuditArea.SignIn, "First account created")]
    [EnableRateLimiting(RateLimits.SignIn)]
    [HttpPost("register")]
    public async Task<ActionResult<ApiMeResponse>> Register(ApiRegisterRequest request) => FromResult(await auth.RegisterAsync(request));

    [Audit(AuditArea.SignIn, "Signed in")]
    [EnableRateLimiting(RateLimits.SignIn)]
    [HttpPost("login")]
    public async Task<ActionResult<ApiMeResponse>> Login(ApiLoginRequest request) => FromResult(await auth.LoginAsync(request));

    [Audit(AuditArea.SignIn, "Signed out")]
    [HttpPost("logout")]
    public async Task<ActionResult> Logout()
    {
        await auth.LogoutAsync();
        return NoContent();
    }

    [Audit(AuditArea.SignIn, "Password changed")]
    [Authorize]
    [EnableRateLimiting(RateLimits.SignIn)]
    [HttpPost("password")]
    public async Task<ActionResult> ChangePassword(ApiChangePasswordRequest request) => FromResult(await auth.ChangePasswordAsync(request));

    [HttpGet("me")]
    public async Task<ActionResult<ApiMeResponse>> Me() => FromResult(await auth.GetMeAsync());
}
