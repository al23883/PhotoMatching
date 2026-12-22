using Veriworn.Services.Models.Companies;

namespace Veriworn.Services.Interfaces;

/// <summary>
/// Companies: the user's own list, plus each company's settings (details, contact,
/// colours, logo, report and certificate templates) and its members. Members can read the settings (the report
/// builder needs them); its Company Admins, and site admins, can change them.
/// </summary>
public interface ICompanyService
{
    /// <summary>The companies a user belongs to (every company, for a site admin), with the figures the dashboard shows.</summary>
    Task<List<ApiMyCompanyResponse>> GetMyCompaniesAsync(string? uid, bool isSiteAdmin);

    Task<List<ApiMyCompanyResponse>> ListMineAsync();

    /// <summary>Creates a company, with the caller as its first Company Admin. Site admins only.</summary>
    Task<ServiceResult<ApiCompanyCreatedResponse>> CreateAsync(ApiCreateCompanyRequest request);

    Task<ServiceResult<ApiCompanySettingsResponse>> GetSettingsAsync(int id);

    Task<ServiceResult<ApiCompanySettingsResponse>> UpdateAsync(int id, ApiUpdateCompanyRequest request);

    Task<ServiceResult<ApiCompanySettingsResponse>> UpdateTemplatesAsync(int id, ApiCompanyTemplatesRequest request);

    /// <summary>Sets how the company's pages look: buttons, stepper and menu (Company Admins).</summary>
    Task<ServiceResult<ApiCompanySettingsResponse>> UpdateAppStyleAsync(int id, ApiCompanyAppStyleRequest request);

    /// <summary>Sets the company's Claude API key (Company Admins). Every AI request for the company uses it.</summary>
    Task<ServiceResult<ApiCompanySettingsResponse>> SetClaudeKeyAsync(int id, ApiClaudeKeyRequest request);

    Task<ServiceResult<ApiCompanySettingsResponse>> DeleteClaudeKeyAsync(int id);

    Task<ServiceResult<ApiFileResponse>> GetLogoAsync(int id);

    Task<ServiceResult<ApiCompanySettingsResponse>> UploadLogoAsync(int id, ApiUploadLogoRequest request);

    Task<ServiceResult<ApiCompanySettingsResponse>> DeleteLogoAsync(int id);

    Task<ServiceResult<List<ApiCompanyMemberResponse>>> ListMembersAsync(int id);

    /// <summary>Adds someone who already has an account (a site admin creates it first, then they're added by email).</summary>
    Task<ServiceResult<List<ApiCompanyMemberResponse>>> AddMemberAsync(int id, ApiAddMemberRequest request);

    Task<ServiceResult<List<ApiCompanyMemberResponse>>> UpdateMemberRoleAsync(int id, string userId, ApiMemberRoleRequest request);

    /// <summary>Removes a member. Anyone can remove themselves (leave); managing others needs a Company Admin.</summary>
    Task<ServiceResult<List<ApiCompanyMemberResponse>>> RemoveMemberAsync(int id, string userId);

    /// <summary>Deletes an empty company (no shirts, libraries or reports), for site admins.</summary>
    Task<ServiceResult> DeleteAsync(int id);
}
