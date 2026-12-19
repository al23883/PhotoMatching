using Wornprint.Services.Models.Companies;

namespace Wornprint.Services.Interfaces;

/// <summary>
/// Companies: the user's own list and switching between them, plus each company's settings (details, contact,
/// colours, logo, report and certificate templates) and its members. Members can read the settings (the report
/// builder needs them); owners and admins of the company, and site admins, can change them.
/// </summary>
public interface ICompanyService
{
    /// <summary>The companies a user belongs to, flagging the one they're working in.</summary>
    Task<List<ApiMyCompanyResponse>> GetMyCompaniesAsync(string? uid, int? current);

    Task<List<ApiMyCompanyResponse>> ListMineAsync();

    Task<ServiceResult<ApiCompanyCreatedResponse>> CreateAsync(ApiCreateCompanyRequest request);

    /// <summary>Makes the company the one the user is working in.</summary>
    Task<ServiceResult<List<ApiMyCompanyResponse>>> SwitchAsync(int id);

    Task<ServiceResult<ApiCompanySettingsResponse>> GetSettingsAsync(int id);

    Task<ServiceResult<ApiCompanySettingsResponse>> UpdateAsync(int id, ApiUpdateCompanyRequest request);

    Task<ServiceResult<ApiCompanySettingsResponse>> UpdateTemplatesAsync(int id, ApiCompanyTemplatesRequest request);

    /// <summary>Sets the company's Claude API key (owners and admins). Every AI request for the company uses it.</summary>
    Task<ServiceResult<ApiCompanySettingsResponse>> SetClaudeKeyAsync(int id, ApiClaudeKeyRequest request);

    Task<ServiceResult<ApiCompanySettingsResponse>> DeleteClaudeKeyAsync(int id);

    Task<ServiceResult<ApiFileResponse>> GetLogoAsync(int id);

    Task<ServiceResult<ApiCompanySettingsResponse>> UploadLogoAsync(int id, ApiUploadLogoRequest request);

    Task<ServiceResult<ApiCompanySettingsResponse>> DeleteLogoAsync(int id);

    Task<ServiceResult<List<ApiCompanyMemberResponse>>> ListMembersAsync(int id);

    /// <summary>Adds someone who already has an account (a site admin creates it first, then they're added by email).</summary>
    Task<ServiceResult<List<ApiCompanyMemberResponse>>> AddMemberAsync(int id, ApiAddMemberRequest request);

    Task<ServiceResult<List<ApiCompanyMemberResponse>>> UpdateMemberRoleAsync(int id, string userId, ApiMemberRoleRequest request);

    /// <summary>Removes a member. Anyone can remove themselves (leave); managing others needs owner/admin.</summary>
    Task<ServiceResult<List<ApiCompanyMemberResponse>>> RemoveMemberAsync(int id, string userId);

    /// <summary>Deletes an empty company (no shirts, libraries or reports), for its owner or a site admin.</summary>
    Task<ServiceResult> DeleteAsync(int id);
}
