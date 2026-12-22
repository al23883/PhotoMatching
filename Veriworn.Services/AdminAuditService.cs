using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Audit;
using Veriworn.Services.Models.Data;

namespace Veriworn.Services;

public sealed class AdminAuditService(VeriwornDbContext db) : IAdminAuditService
{
    public async Task<ApiPagedResponse<ApiAuditEventResponse>> ListAsync(ApiAuditQuery query)
    {
        var q = db.AuditEvents.AsNoTracking();
        if (query.Area is { } area) q = q.Where(a => a.Area == area);
        if (query.CompanyId is { } companyId) q = q.Where(a => a.CompanyId == companyId);
        // Asking for page views and hiding them at once: what was asked for wins.
        if (query.HidePageViews && query.Area is null) q = q.Where(a => a.Area != AuditArea.PageViews);
        if (query.FailedOnly) q = q.Where(a => !a.Succeeded);
        // An entry done several times covers the whole time from its first to its last.
        if (query.From is { } from) q = q.Where(a => a.LastUtc >= from);
        if (query.To is { } to) q = q.Where(a => a.CreatedUtc < to);
        if (Text.Clean(query.Search, 200) is { } search)
            q = q.Where(a => a.Action.Contains(search) || a.Subject!.Contains(search) || a.Outcome!.Contains(search)
                || a.UserName!.Contains(search) || a.UserEmail!.Contains(search) || a.CompanyName!.Contains(search) || a.IpAddress!.Contains(search));

        var desc = query.Descending;
        q = query.SortBy?.ToLowerInvariant() switch
        {
            "company" => (desc ? q.OrderByDescending(a => a.CompanyName) : q.OrderBy(a => a.CompanyName)).ThenByDescending(a => a.Id),
            "user" => (desc ? q.OrderByDescending(a => a.UserEmail) : q.OrderBy(a => a.UserEmail)).ThenByDescending(a => a.Id),
            "ipaddress" => (desc ? q.OrderByDescending(a => a.IpAddress) : q.OrderBy(a => a.IpAddress)).ThenByDescending(a => a.Id),
            "area" => (desc ? q.OrderByDescending(a => a.Area) : q.OrderBy(a => a.Area)).ThenByDescending(a => a.Id),
            "action" => (desc ? q.OrderByDescending(a => a.Action) : q.OrderBy(a => a.Action)).ThenByDescending(a => a.Id),
            "createdutc" when !desc => q.OrderBy(a => a.Id),
            _ => q.OrderByDescending(a => a.Id),
        };
        var (page, size) = (Math.Max(1, query.Page), Math.Clamp(query.PageSize, 1, 200));
        var total = await q.CountAsync();
        // The developer information can be long, so it is only sent with a single entry.
        var rows = await q.Skip((page - 1) * size).Take(size).Select(a => new AuditEvent
        {
            Id = a.Id, CreatedUtc = a.CreatedUtc, LastUtc = a.LastUtc, Count = a.Count, CompanyId = a.CompanyId, CompanyName = a.CompanyName,
            UserId = a.UserId, UserName = a.UserName, UserEmail = a.UserEmail, Area = a.Area, Action = a.Action, Subject = a.Subject,
            Outcome = a.Outcome, Succeeded = a.Succeeded, ShirtId = a.ShirtId, IpAddress = a.IpAddress,
        }).ToListAsync();
        return new([.. rows.Select(AuditMapper.ToResponse)], total, page, size);
    }

    public async Task<ServiceResult<ApiAuditEventDetailResponse>> GetAsync(long id)
    {
        var a = await db.AuditEvents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (a is null) return ServiceError.NotFound();
        return new ApiAuditEventDetailResponse(AuditMapper.ToResponse(a), a.DeveloperInformation);
    }
}
