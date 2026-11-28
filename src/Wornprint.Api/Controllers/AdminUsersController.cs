using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Admin;

namespace Wornprint.Api.Controllers;

[Authorize(Roles = Roles.Admin)]
[Route("api/admin/users")]
public sealed class AdminUsersController(IAdminUserService users) : ApiControllerBase
{
    [HttpGet]
    public Task<List<ApiAdminUserResponse>> List() => users.ListAsync();

    [HttpPost]
    public async Task<ActionResult<ApiUserCreatedResponse>> Create(ApiCreateUserRequest request) => FromResult(await users.CreateAsync(request));

    [HttpPut("{id}")]
    public async Task<ActionResult> Update(string id, ApiUpdateUserRequest request) => FromResult(await users.UpdateAsync(id, request));

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(string id) => FromResult(await users.DeleteAsync(id));

    [HttpPost("{id}/lock")]
    public async Task<ActionResult> SetLocked(string id, ApiLockUserRequest request) => FromResult(await users.SetLockedAsync(id, request));

    [HttpPost("{id}/password")]
    public async Task<ActionResult> ResetPassword(string id, ApiResetPasswordRequest request) => FromResult(await users.ResetPasswordAsync(id, request));
}
