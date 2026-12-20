using Microsoft.Extensions.DependencyInjection;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Interfaces;

namespace Veriworn.Services.Vision;

/// <summary>
/// Writes each AI round trip to the AiLogs table. Requests run in parallel from many places, so each entry is
/// saved with a database context of its own rather than the caller's (which may be busy or hold other changes).
/// </summary>
public class DbAiCallLog(IServiceScopeFactory scopes) : IAiCallLog
{
    public async Task WriteAsync(AiCallEntry e, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<VeriwornDbContext>();
        db.AiLogs.Add(new AiLog
        {
            CallId = e.CallId, Turn = e.Turn, Stage = Cut(e.Stage, 30)!, Model = Cut(e.Model, 100)!, Kind = e.Kind,
            ItemId = Cut(e.ItemId, 100), BatchId = Cut(e.BatchId, 100), MessageId = Cut(e.MessageId, 100),
            CompanyId = e.Trace.CompanyId, ShirtId = e.Trace.ShirtId, RunId = e.Trace.RunId,
            SourceImageId = e.Trace.SourceImageId, SightingId = e.Trace.SightingId, ComparisonId = e.Trace.ComparisonId,
            StartedUtc = e.StartedUtc, DurationMs = e.DurationMs,
            RequestJson = e.RequestJson, ResponseJson = e.ResponseJson, StopReason = Cut(e.StopReason, 30),
            InputTokens = e.InputTokens, CacheReadTokens = e.CacheReadTokens, CacheWriteTokens = e.CacheWriteTokens,
            OutputTokens = e.OutputTokens, CostUsd = e.CostUsd, Error = Cut(e.Error, 2000),
        });
        await db.SaveChangesAsync(ct);
    }

    private static string? Cut(string? s, int max) => s is null || s.Length <= max ? s : s[..max];
}
