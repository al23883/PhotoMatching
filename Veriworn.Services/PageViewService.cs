using Veriworn.Core.Enum;
using Veriworn.Services.Auditing;
using Veriworn.Services.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Audit;

namespace Veriworn.Services;

public sealed class PageViewService(ICurrentCompany company, IAuditSubjects subjects, AuditNotes notes) : IPageViewService
{
    public async Task<ServiceResult> RecordAsync(ApiPageViewRequest request)
    {
        // What follows the "?" is left out: it isn't part of which page it is, and can hold things that shouldn't be kept.
        var path = Text.Clean(request.Path?.Split('?', '#')[0], 200);
        if (path is null || !path.StartsWith('/')) return ServiceError.BadRequest("Say which page was opened.");

        // The company, and the shirt, are worked out from the address, and only named when the user has access to them.
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        AuditSubjectName? subject = null;
        if (parts.Length > 0 && await company.OpenAsync(parts[0]) && parts.Length > 2)
            subject = parts[1] switch
            {
                "shirts" => await subjects.FindAsync(AuditSubject.Shirt, parts[2]),
                "results" => await subjects.FindAsync(AuditSubject.Run, parts[2]),
                _ => null,
            };
        var page = Text.Clean(request.Page, 90);
        notes.Set(AuditArea.PageViews, AuditActions.PageViewed, page is null ? path : $"{page} ({path})", subject);
        return ServiceResult.Success();
    }
}
