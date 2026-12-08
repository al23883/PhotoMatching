using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Api.Mapping;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Companies;

namespace Wornprint.Api.Controllers;

/// <summary>The user's companies, each company's settings and logo, and its members.</summary>
[Authorize]
[Route("api/companies")]
public sealed class CompaniesController(ICompanyService companies) : ApiControllerBase
{
    // ---- The user's companies ----
    [HttpGet]
    public Task<List<ApiMyCompanyResponse>> ListMine() => companies.ListMineAsync();

    [HttpPost]
    public async Task<ActionResult<ApiCompanyCreatedResponse>> Create(ApiCreateCompanyRequest request) => FromResult(await companies.CreateAsync(request));

    [HttpPost("{id:int}/switch")]
    public async Task<ActionResult<List<ApiMyCompanyResponse>>> Switch(int id) => FromResult(await companies.SwitchAsync(id));

    // ---- Settings ----
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> Get(int id) => FromResult(await companies.GetSettingsAsync(id));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> Update(int id, ApiUpdateCompanyRequest request) =>
        FromResult(await companies.UpdateAsync(id, request));

    [HttpPut("{id:int}/templates")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> UpdateTemplates(int id, ApiCompanyTemplatesRequest request) =>
        FromResult(await companies.UpdateTemplatesAsync(id, request));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id) => FromResult(await companies.DeleteAsync(id));

    // ---- Logo ----
    // The company's Claude API key (write-only: it is never read back).
    [HttpPut("{id:int}/claude-key")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> SetClaudeKey(int id, ApiClaudeKeyRequest request) =>
        FromResult(await companies.SetClaudeKeyAsync(id, request));

    [HttpDelete("{id:int}/claude-key")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> DeleteClaudeKey(int id) => FromResult(await companies.DeleteClaudeKeyAsync(id));

    [HttpGet("{id:int}/logo")]
    public async Task<ActionResult> GetLogo(int id) => FromFile(await companies.GetLogoAsync(id));

    /// <summary>Multipart form with one image file.</summary>
    [HttpPut("{id:int}/logo")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> UploadLogo(int id)
    {
        var form = await Request.ReadFormAsync();
        return FromResult(await companies.UploadLogoAsync(id, form.ToUploadLogoRequest()));
    }

    [HttpDelete("{id:int}/logo")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> DeleteLogo(int id) => FromResult(await companies.DeleteLogoAsync(id));

    // ---- Members ----
    [HttpGet("{id:int}/members")]
    public async Task<ActionResult<List<ApiCompanyMemberResponse>>> ListMembers(int id) => FromResult(await companies.ListMembersAsync(id));

    [HttpPost("{id:int}/members")]
    public async Task<ActionResult<List<ApiCompanyMemberResponse>>> AddMember(int id, ApiAddMemberRequest request) =>
        FromResult(await companies.AddMemberAsync(id, request));

    [HttpPut("{id:int}/members/{userId}")]
    public async Task<ActionResult<List<ApiCompanyMemberResponse>>> UpdateMemberRole(int id, string userId, ApiMemberRoleRequest request) =>
        FromResult(await companies.UpdateMemberRoleAsync(id, userId, request));

    [HttpDelete("{id:int}/members/{userId}")]
    public async Task<ActionResult<List<ApiCompanyMemberResponse>>> RemoveMember(int id, string userId) =>
        FromResult(await companies.RemoveMemberAsync(id, userId));
}
