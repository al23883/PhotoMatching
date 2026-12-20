using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.AiLogs;

namespace Veriworn.Services;

public sealed class AiLogService(VeriwornDbContext db, ICurrentUser currentUser, ICurrentCompany currentCompany) : IAiLogService
{
    /// <summary>Most rows one list returns (newest first); the totals still cover every matching row.</summary>
    private const int MaxRows = 500;

    private static readonly Expression<Func<AiLog, ApiAiLogSummaryResponse>> ToSummary = l => new ApiAiLogSummaryResponse(
        l.Id, l.CallId, l.Turn, l.Stage, l.Model, l.Kind, l.StartedUtc, l.DurationMs, l.StopReason,
        l.InputTokens, l.CacheReadTokens, l.CacheWriteTokens, l.OutputTokens, l.CostUsd, l.Error,
        l.ShirtId, l.RunId, l.SourceImageId, l.SightingId, l.ComparisonId);
    private static readonly Func<AiLog, ApiAiLogSummaryResponse> ToSummaryFn = ToSummary.Compile();

    public async Task<ServiceResult<ApiAiLogListResponse>> ListAsync(ApiAiLogQuery q)
    {
        if (q.RunId is null && q.ShirtId is null) return ServiceError.BadRequest("Give a shirt or a run.");
        if (Denied() is { } denied) return denied;
        // Another company's shirt or run is simply not found.
        var cid = currentCompany.Id;
        if (q.RunId is int runId && !await db.Runs.AnyAsync(x => x.Id == runId && x.CompanyId == cid)) return ServiceError.NotFound();
        if (q.ShirtId is int shirtId && !await db.Shirts.AnyAsync(x => x.Id == shirtId && x.CompanyId == cid)) return ServiceError.NotFound();

        var logs = db.AiLogs.AsNoTracking().Where(l => l.CompanyId == cid);
        if (q.ShirtId is int s) logs = logs.Where(l => l.ShirtId == s);
        if (q.RunId is int r) logs = logs.Where(l => l.RunId == r);
        if (q.SourceImageId is int img) logs = logs.Where(l => l.SourceImageId == img);
        if (q.SightingId is int sg) logs = logs.Where(l => l.SightingId == sg);
        if (q.ComparisonId is int c) logs = logs.Where(l => l.ComparisonId == c);
        if (!string.IsNullOrWhiteSpace(q.Stage)) logs = logs.Where(l => l.Stage == q.Stage);

        var totals = await logs.GroupBy(_ => 1).Select(g => new
        {
            Count = g.Count(),
            In = g.Sum(l => l.InputTokens + l.CacheReadTokens + l.CacheWriteTokens),
            Out = g.Sum(l => l.OutputTokens),
            Cost = g.Sum(l => l.CostUsd),
            Errors = g.Count(l => l.Error != null),
        }).FirstOrDefaultAsync();
        var items = await logs.OrderByDescending(l => l.Id).Take(MaxRows).Select(ToSummary).ToListAsync();
        return new ApiAiLogListResponse(items, totals?.Count ?? 0, totals?.In ?? 0, totals?.Out ?? 0, totals?.Cost ?? 0, totals?.Errors ?? 0);
    }

    public async Task<ServiceResult<ApiAiLogDetailResponse>> GetAsync(long id)
    {
        if (Denied() is { } denied) return denied;
        var log = await db.AiLogs.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id && l.CompanyId == currentCompany.Id);
        if (log is null) return ServiceError.NotFound();
        return new ApiAiLogDetailResponse(ToSummaryFn(log), log.ItemId, log.BatchId, log.MessageId, log.RequestJson, log.ResponseJson);
    }

    /// <summary>Null when the user may read the company's AI log (its owners and admins, and site admins in it); otherwise the error to return.</summary>
    private ServiceError? Denied() =>
        currentCompany.Id is null ? ServiceError.NotFound()
        : currentUser.IsSiteAdmin || currentCompany.Role is CompanyRole.Owner or CompanyRole.Admin ? null
        : ServiceError.Forbidden();
}
