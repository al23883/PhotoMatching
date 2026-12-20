using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.API.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Companies;

namespace Veriworn.API.Controllers;

/// <summary>One company's details, branding, templates, AI key and members. Site admins can manage any company's.</summary>
[CompanyAccess(AllowSiteAdmin = true)]
[Route(Prefix + "settings")]
public sealed class CompanySettingsController(ICompanyService companies, ICurrentCompany company) : CompanyBaseController
{
    private int Id => company.Id!.Value;

    [HttpGet]
    public async Task<ActionResult<ApiCompanySettingsResponse>> Get() => FromResult(await companies.GetSettingsAsync(Id));

    [HttpPut]
    public async Task<ActionResult<ApiCompanySettingsResponse>> Update(ApiUpdateCompanyRequest request) => FromResult(await companies.UpdateAsync(Id, request));

    [HttpPut("templates")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> UpdateTemplates(ApiCompanyTemplatesRequest request) =>
        FromResult(await companies.UpdateTemplatesAsync(Id, request));

    /// <summary>The look of the company's pages: buttons, stepper and menu.</summary>
    [HttpPut("app-style")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> UpdateAppStyle(ApiCompanyAppStyleRequest request) =>
        FromResult(await companies.UpdateAppStyleAsync(Id, request));

    [HttpDelete]
    public async Task<ActionResult> Delete() => FromResult(await companies.DeleteAsync(Id));

    // ---- The company's Claude API key (write-only: it is never read back) ----
    [HttpPut("claude-key")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> SetClaudeKey(ApiClaudeKeyRequest request) =>
        FromResult(await companies.SetClaudeKeyAsync(Id, request));

    [HttpDelete("claude-key")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> DeleteClaudeKey() => FromResult(await companies.DeleteClaudeKeyAsync(Id));

    // ---- Logo ----
    [HttpGet("logo")]
    public async Task<ActionResult> GetLogo() => FromFile(await companies.GetLogoAsync(Id));

    /// <summary>Multipart form with one image file.</summary>
    [HttpPut("logo")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> UploadLogo()
    {
        var form = await Request.ReadFormAsync();
        return FromResult(await companies.UploadLogoAsync(Id, form.ToUploadLogoRequest()));
    }

    [HttpDelete("logo")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> DeleteLogo() => FromResult(await companies.DeleteLogoAsync(Id));

    // ---- Members ----
    [HttpGet("members")]
    public async Task<ActionResult<List<ApiCompanyMemberResponse>>> ListMembers() => FromResult(await companies.ListMembersAsync(Id));

    [HttpPost("members")]
    public async Task<ActionResult<List<ApiCompanyMemberResponse>>> AddMember(ApiAddMemberRequest request) => FromResult(await companies.AddMemberAsync(Id, request));

    [HttpPut("members/{userId}")]
    public async Task<ActionResult<List<ApiCompanyMemberResponse>>> UpdateMemberRole(string userId, ApiMemberRoleRequest request) =>
        FromResult(await companies.UpdateMemberRoleAsync(Id, userId, request));

    [HttpDelete("members/{userId}")]
    public async Task<ActionResult<List<ApiCompanyMemberResponse>>> RemoveMember(string userId) => FromResult(await companies.RemoveMemberAsync(Id, userId));
}
