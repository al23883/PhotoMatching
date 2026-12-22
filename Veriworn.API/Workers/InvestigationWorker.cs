using System.Text.Json;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Data;
using Veriworn.Services.Auditing;
using Veriworn.Services.Investigations;
using Veriworn.Services.Interfaces;

namespace Veriworn.API.Workers;

/// <summary>Processes queued investigation runs one at a time (each run parallelises its own API calls).</summary>
public class InvestigationWorker(Channel<int> queue, IServiceScopeFactory scopes, ILogger<InvestigationWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RecoverAsync(stoppingToken);

        await foreach (var runId in queue.Reader.ReadAllAsync(stoppingToken))
        {
            using var scope = scopes.CreateScope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<IInvestigationRunner>().RunAsync(runId, stoppingToken);
                await AuditAsync(scope.ServiceProvider, runId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Run {RunId} crashed", runId);
            }
        }
    }

    /// <summary>Puts how the run ended in the audit log, under whoever started it.</summary>
    private static async Task AuditAsync(IServiceProvider services, int runId)
    {
        var run = await services.GetRequiredService<VeriwornDbContext>().Runs.AsNoTracking().Where(r => r.Id == runId)
            .Select(r => new { r.Status, r.OwnerId, r.CompanyId, r.ShirtId, r.Shirt!.Title, r.ComparedCount, r.TotalImages, r.Error, r.Model, r.CostUsd, r.StartedUtc, r.FinishedUtc })
            .FirstOrDefaultAsync();
        if (run is null || run.Status is not (RunStatus.Completed or RunStatus.Failed)) return;
        var completed = run.Status == RunStatus.Completed;
        await services.GetRequiredService<IAuditLog>().WriteAsync(new AuditEntry(AuditArea.Analysis, "Analysis finished")
        {
            UserId = run.OwnerId, CompanyId = run.CompanyId, ShirtId = run.ShirtId, Subject = run.Title, Succeeded = completed,
            Outcome = completed ? $"Results #{runId}: {run.ComparedCount} of {run.TotalImages} photos compared" : $"Results #{runId}",
            DeveloperInformation = JsonSerializer.Serialize(new { source = "Background worker", runId, run.Model, run.CostUsd, run.StartedUtc, run.FinishedUtc, run.Error }, JsonSerializerOptions.Web),
        });
    }

    /// <summary>How long after it started an interrupted run is still picked up again. Older ones are failed instead,
    /// so a run that keeps crashing the API can't be retried for ever.</summary>
    private static readonly TimeSpan ResumeWindow = TimeSpan.FromHours(24);

    /// <summary>
    /// On start-up: re-queue runs that never started, resume runs that were interrupted mid-way (they carry on from
    /// what they had saved: scanned photos and finished comparisons are kept), and fail runs too old to resume.
    /// </summary>
    private async Task RecoverAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VeriwornDbContext>();
        var open = await db.Runs.Where(r => r.Status != RunStatus.Completed && r.Status != RunStatus.Failed).ToListAsync(ct);
        var requeue = new List<int>();
        foreach (var run in open)
        {
            if (run.Status == RunStatus.Queued) { requeue.Add(run.Id); continue; }
            if (run.StartedUtc is { } started && DateTime.UtcNow - started < ResumeWindow)
            {
                run.Status = RunStatus.Queued;
                run.StatusMessage = "Interrupted when the API stopped; resuming where it left off...";
                requeue.Add(run.Id);
                log.LogInformation("Resuming run {RunId} after a restart", run.Id);
                continue;
            }
            run.Status = RunStatus.Failed;
            run.Error = run.StatusMessage = "Interrupted because the API stopped. Start a new run.";
            run.FinishedUtc = DateTime.UtcNow;
        }
        // A shirt left half-studied is marked failed; a resumed run that needs it studies it again.
        var stuck = await db.Shirts.Where(s => s.FingerprintStatus == FingerprintStatus.Building).ToListAsync(ct);
        foreach (var s in stuck) { s.FingerprintStatus = FingerprintStatus.Failed; s.FingerprintError = "Interrupted."; }
        await db.SaveChangesAsync(ct);
        foreach (var id in requeue.OrderBy(id => id)) await queue.Writer.WriteAsync(id, ct);
    }
}
