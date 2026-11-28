using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Data;
using Wornprint.Data.Services;

namespace Wornprint.Api.Workers;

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
                await scope.ServiceProvider.GetRequiredService<InvestigationRunner>().RunAsync(runId, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Run {RunId} crashed", runId);
            }
        }
    }

    /// <summary>On start-up: re-queue runs that never started, and fail ones interrupted mid-way.</summary>
    private async Task RecoverAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WornprintDbContext>();
        var open = await db.Runs.Where(r => r.Status != RunStatus.Completed && r.Status != RunStatus.Failed).ToListAsync(ct);
        foreach (var run in open)
        {
            if (run.Status == RunStatus.Queued) { await queue.Writer.WriteAsync(run.Id, ct); continue; }
            run.Status = RunStatus.Failed;
            run.Error = run.StatusMessage = "Interrupted because the API stopped. Start a new run.";
            run.FinishedUtc = DateTime.UtcNow;
        }
        var stuck = await db.Shirts.Where(s => s.FingerprintStatus == FingerprintStatus.Building).ToListAsync(ct);
        foreach (var s in stuck) { s.FingerprintStatus = FingerprintStatus.Failed; s.FingerprintError = "Interrupted."; }
        await db.SaveChangesAsync(ct);
    }
}
