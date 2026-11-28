using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Api.Mapping;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Profile;

namespace Wornprint.Api.Controllers;

/// <summary>The signed-in user's own profile and signatures.</summary>
[Authorize]
[Route("api/profile")]
public sealed class ProfileController(IProfileService profile) : ApiControllerBase
{
    [HttpGet]
    public Task<ApiProfileResponse> Get() => profile.GetAsync();

    [HttpPut]
    public Task<ApiProfileResponse> Update(ApiUpdateProfileRequest request) => profile.UpdateAsync(request);

    [HttpGet("signatures/{id:int}/file")]
    public async Task<ActionResult> GetSignatureFile(int id) => FromFile(await profile.GetSignatureFileAsync(id));

    /// <summary>Multipart form: "file" (an image) or "drawn" (a PNG data URL), plus label, signerName, signerRole, isDefault, removeBackground.</summary>
    [HttpPost("signatures")]
    public async Task<ActionResult<ApiProfileResponse>> AddSignature()
    {
        var form = await Request.ReadFormAsync();
        return FromResult(await profile.AddSignatureAsync(form.ToAddSignatureRequest()));
    }

    [HttpPut("signatures/{id:int}")]
    public async Task<ActionResult<ApiProfileResponse>> UpdateSignature(int id, ApiUpdateSignatureRequest request) =>
        FromResult(await profile.UpdateSignatureAsync(id, request));

    [HttpDelete("signatures/{id:int}")]
    public async Task<ActionResult<ApiProfileResponse>> DeleteSignature(int id) => FromResult(await profile.DeleteSignatureAsync(id));
}
