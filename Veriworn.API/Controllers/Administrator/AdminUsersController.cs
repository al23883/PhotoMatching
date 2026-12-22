using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Admin;

namespace Veriworn.API.Controllers.Administrator;

[Authorize(Roles = Roles.Admin)]
[Route("api/admin/users")]
public sealed class AdminUsersController(IAdminUserService users) : BaseController
{
    [HttpGet]
    public Task<List<ApiAdminUserResponse>> List() => users.ListAsync();

    [Audit(AuditArea.Users, "User created", Subject = AuditSubject.User)]
    [HttpPost]
    public async Task<ActionResult<ApiUserCreatedResponse>> Create(ApiCreateUserRequest request) => FromResult(await users.CreateAsync(request));

    [Audit(AuditArea.Users, "User changed", Subject = AuditSubject.User, KeepRequest = true)]
    [HttpPut("{id}")]
    public async Task<ActionResult> Update(string id, ApiUpdateUserRequest request) => FromResult(await users.UpdateAsync(id, request));

    [Audit(AuditArea.Users, "User deleted", Subject = AuditSubject.User)]
    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(string id) => FromResult(await users.DeleteAsync(id));

    [Audit(AuditArea.Users, "User locked or unlocked", Subject = AuditSubject.User)]
    [HttpPost("{id}/lock")]
    public async Task<ActionResult> SetLocked(string id, ApiLockUserRequest request) => FromResult(await users.SetLockedAsync(id, request));

    [Audit(AuditArea.Users, "User password reset", Subject = AuditSubject.User)]
    [HttpPost("{id}/password")]
    public async Task<ActionResult> ResetPassword(string id, ApiResetPasswordRequest request) => FromResult(await users.ResetPasswordAsync(id, request));
}
