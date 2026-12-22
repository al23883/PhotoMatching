using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.API.Helpers;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Profile;

namespace Veriworn.API.Controllers;

/// <summary>The signed-in user's own profile and signatures.</summary>
[Authorize]
[Route("api/profile")]
public sealed class ProfileController(IProfileService profile) : BaseController
{
    [HttpGet]
    public Task<ApiProfileResponse> Get() => profile.GetAsync();

    [Audit(AuditArea.Profile, "Profile changed", KeepRequest = true)]
    [HttpPut]
    public Task<ApiProfileResponse> Update(ApiUpdateProfileRequest request) => profile.UpdateAsync(request);

    [HttpGet("signatures/{id:int}/file")]
    public async Task<ActionResult> GetSignatureFile(int id) => FromFile(await profile.GetSignatureFileAsync(id));

    /// <summary>Multipart form: "file" (an image) or "drawn" (a PNG data URL), plus label, signerName, signerRole, isDefault, removeBackground.</summary>
    [Audit(AuditArea.Profile, "Signature added")]
    [HttpPost("signatures")]
    public async Task<ActionResult<ApiProfileResponse>> AddSignature()
    {
        var form = await Request.ReadFormAsync();
        return FromResult(await profile.AddSignatureAsync(form.ToAddSignatureRequest()));
    }

    [Audit(AuditArea.Profile, "Signature changed", KeepRequest = true)]
    [HttpPut("signatures/{id:int}")]
    public async Task<ActionResult<ApiProfileResponse>> UpdateSignature(int id, ApiUpdateSignatureRequest request) =>
        FromResult(await profile.UpdateSignatureAsync(id, request));

    [Audit(AuditArea.Profile, "Signature deleted")]
    [HttpDelete("signatures/{id:int}")]
    public async Task<ActionResult<ApiProfileResponse>> DeleteSignature(int id) => FromResult(await profile.DeleteSignatureAsync(id));
}
