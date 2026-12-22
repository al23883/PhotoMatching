using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.API.Helpers;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Companies;

namespace Veriworn.API.Controllers;

/// <summary>One company's details, branding, templates, AI key and members. Company Admins can change them.</summary>
[Route(Prefix + "settings")]
public sealed class CompanySettingsController(ICompanyService companies, ICurrentCompany company) : CompanyBaseController
{
    private int Id => company.Id!.Value;

    [HttpGet]
    public async Task<ActionResult<ApiCompanySettingsResponse>> Get() => FromResult(await companies.GetSettingsAsync(Id));

    [Audit(AuditArea.Company, "Company details changed", KeepRequest = true)]
    [HttpPut]
    public async Task<ActionResult<ApiCompanySettingsResponse>> Update(ApiUpdateCompanyRequest request) => FromResult(await companies.UpdateAsync(Id, request));

    [Audit(AuditArea.Company, "Document templates changed")]
    [HttpPut("templates")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> UpdateTemplates(ApiCompanyTemplatesRequest request) =>
        FromResult(await companies.UpdateTemplatesAsync(Id, request));

    /// <summary>The look of the company's pages: buttons, stepper and menu.</summary>
    [Audit(AuditArea.Company, "App style changed", KeepRequest = true)]
    [HttpPut("app-style")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> UpdateAppStyle(ApiCompanyAppStyleRequest request) =>
        FromResult(await companies.UpdateAppStyleAsync(Id, request));

    [Audit(AuditArea.Company, "Company deleted")]
    [HttpDelete]
    public async Task<ActionResult> Delete() => FromResult(await companies.DeleteAsync(Id));

    // ---- The company's Claude API key (write-only: it is never read back) ----
    [Audit(AuditArea.Company, "AI key set")]
    [HttpPut("claude-key")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> SetClaudeKey(ApiClaudeKeyRequest request) =>
        FromResult(await companies.SetClaudeKeyAsync(Id, request));

    [Audit(AuditArea.Company, "AI key removed")]
    [HttpDelete("claude-key")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> DeleteClaudeKey() => FromResult(await companies.DeleteClaudeKeyAsync(Id));

    // ---- Logo ----
    [HttpGet("logo")]
    public async Task<ActionResult> GetLogo() => FromFile(await companies.GetLogoAsync(Id));

    /// <summary>Multipart form with one image file.</summary>
    [Audit(AuditArea.Company, "Logo changed")]
    [HttpPut("logo")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> UploadLogo()
    {
        var form = await Request.ReadFormAsync();
        return FromResult(await companies.UploadLogoAsync(Id, form.ToUploadLogoRequest()));
    }

    [Audit(AuditArea.Company, "Logo removed")]
    [HttpDelete("logo")]
    public async Task<ActionResult<ApiCompanySettingsResponse>> DeleteLogo() => FromResult(await companies.DeleteLogoAsync(Id));

    // ---- Members ----
    [HttpGet("members")]
    public async Task<ActionResult<List<ApiCompanyMemberResponse>>> ListMembers() => FromResult(await companies.ListMembersAsync(Id));

    [Audit(AuditArea.Company, "Member added", KeepRequest = true)]
    [HttpPost("members")]
    public async Task<ActionResult<List<ApiCompanyMemberResponse>>> AddMember(ApiAddMemberRequest request) => FromResult(await companies.AddMemberAsync(Id, request));

    [Audit(AuditArea.Company, "Member role changed", Subject = AuditSubject.User, Id = "userId", KeepRequest = true)]
    [HttpPut("members/{userId}")]
    public async Task<ActionResult<List<ApiCompanyMemberResponse>>> UpdateMemberRole(string userId, ApiMemberRoleRequest request) =>
        FromResult(await companies.UpdateMemberRoleAsync(Id, userId, request));

    [Audit(AuditArea.Company, "Member removed", Subject = AuditSubject.User, Id = "userId")]
    [HttpDelete("members/{userId}")]
    public async Task<ActionResult<List<ApiCompanyMemberResponse>>> RemoveMember(string userId) => FromResult(await companies.RemoveMemberAsync(Id, userId));
}
