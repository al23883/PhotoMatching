using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Data;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.AiLogs;
using Wornprint.Services.Models.Common;

namespace Wornprint.Services.Implementations;

public sealed class AiLogService(WornprintDbContext db, ICurrentUser currentUser) : IAiLogService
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
        // The shirt or run decides whose log this is (and so who may read it).
        int? companyId = q.RunId is int runId
            ? await db.Runs.Where(r => r.Id == runId).Select(r => (int?)r.CompanyId).FirstOrDefaultAsync()
            : q.ShirtId is int shirtId
                ? await db.Shirts.Where(s => s.Id == shirtId).Select(s => (int?)s.CompanyId).FirstOrDefaultAsync()
                : null;
        if (q.RunId is null && q.ShirtId is null) return ServiceError.BadRequest("Give a shirt or a run.");
        if (companyId is not int cid) return ServiceError.NotFound();
        if (await CheckAccessAsync(cid) is { } denied) return denied;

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
        var log = await db.AiLogs.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        if (log?.CompanyId is not int cid) return ServiceError.NotFound();
        if (await CheckAccessAsync(cid) is { } denied) return denied;
        return new ApiAiLogDetailResponse(ToSummaryFn(log), log.ItemId, log.BatchId, log.MessageId, log.RequestJson, log.ResponseJson);
    }

    /// <summary>Null when the user may read the company's AI log; otherwise the error to return.</summary>
    private async Task<ServiceError?> CheckAccessAsync(int companyId)
    {
        if (currentUser.IsSiteAdmin) return null;
        var role = await db.RoleInAsync(currentUser.Id, companyId);
        return role switch
        {
            null => ServiceError.NotFound(),   // not a member: don't reveal that it exists
            CompanyRole.Owner or CompanyRole.Admin => null,
            _ => ServiceError.Forbidden(),
        };
    }
}
