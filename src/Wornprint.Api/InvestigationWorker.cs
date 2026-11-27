using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Wornprint.Core;
using Wornprint.Core.Domain;
using Wornprint.Data;
using Wornprint.Data.Services;

namespace Wornprint.Api;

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

/// <summary>Resolves where uploaded reference photos are kept.</summary>
public class StoragePaths(IOptions<StorageOptions> options, IWebHostEnvironment env)
{
    public string Root => Path.GetFullPath(Path.Combine(env.ContentRootPath, options.Value.Root));
    public string ShirtFolder(int shirtId) => Directory.CreateDirectory(Path.Combine(Root, "shirts", shirtId.ToString())).FullName;
    /// <summary>Managed folder that holds match photos uploaded for a library (as opposed to a user's own folder).</summary>
    public string LibraryFolder(int libraryId) => Directory.CreateDirectory(Path.Combine(Root, "libraries", libraryId.ToString())).FullName;
    /// <summary>True when a library's location is a managed upload folder we own (and may delete).</summary>
    public bool IsManagedLibrary(string? location) =>
        !string.IsNullOrEmpty(location) && Path.GetFullPath(location).StartsWith(Path.Combine(Root, "libraries"), StringComparison.OrdinalIgnoreCase);
}
