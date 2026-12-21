using Veriworn.Services.Models.Admin;
using Veriworn.Services.Models.Files;

namespace Veriworn.Services.Interfaces;

/// <summary>Every report issued on the site, by shirt, from the audit log.</summary>
public interface IAdminIssuedReportService
{
    /// <summary>One entry per shirt's report, most recently issued first.</summary>
    Task<List<ApiAdminIssuedReportResponse>> ListAsync();

    /// <summary>The main photo of a shirt on the list; not found for a shirt that has never had a report issued.</summary>
    Task<ServiceResult<ApiFileResponse>> GetPhotoAsync(int shirtId);
}
