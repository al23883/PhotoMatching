using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Veriworn.Data;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Data;

namespace Veriworn.Mws;

/// <summary>
/// The spider as a background job of the API (a singleton). A run gets its own scope and database context, and is
/// cancelled when an admin stops it or the API shuts down; either way it saves its checkpoint and records why it stopped.
/// </summary>
public sealed class SpiderJob(IServiceScopeFactory scopes, IOptions<SpiderOptions> options, IHostApplicationLifetime lifetime, ILogger<SpiderJob> logger)
    : ISpiderJob
{
    private readonly Lock _lock = new();
    private CancellationTokenSource? _cts;
    private Task? _task;

    public bool IsRunning
    {
        get { lock (_lock) return _task is { IsCompleted: false }; }
    }

    public bool Start(bool fromScratch, int? maxPages, string? startedBy)
    {
        lock (_lock)
        {
            if (_task is { IsCompleted: false }) return false;
            _cts = CancellationTokenSource.CreateLinkedTokenSource(lifetime.ApplicationStopping);
            var token = _cts.Token;
            var runOptions = Copy(options.Value, maxPages);
            _task = Task.Run(() => RunAsync(fromScratch, startedBy, runOptions, token), CancellationToken.None);
            return true;
        }
    }

    public bool Stop()
    {
        lock (_lock)
        {
            if (_task is not { IsCompleted: false }) return false;
            _cts?.Cancel();
            return true;
        }
    }

    public async Task MarkDeadRunsAsync()
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<VeriwornDbContext>();
        await new SizeSpider(db, options.Value).MarkDeadRunsAsync();
    }

    private async Task RunAsync(bool fromScratch, string? startedBy, SpiderOptions runOptions, CancellationToken ct)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<VeriwornDbContext>();
            var run = await new SizeSpider(db, runOptions).RunAsync(fromScratch, startedBy, ct);
            if (run is null) logger.LogWarning("Size spider not started: another run is going (perhaps in the console app).");
            else logger.LogInformation("Size spider run {RunId} ended: {Status}, {Reason}", run.RunId, run.Status, run.StopReason);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Size spider run crashed");
        }
    }

    private static SpiderOptions Copy(SpiderOptions o, int? maxPages) => new()
    {
        BaseUrl = o.BaseUrl, SourceName = o.SourceName, UserAgent = o.UserAgent, MinDelaySeconds = o.MinDelaySeconds,
        MaxDelaySeconds = o.MaxDelaySeconds, MaxRateLimitRetries = o.MaxRateLimitRetries, MaxConsecutiveFailures = o.MaxConsecutiveFailures,
        MaxPages = maxPages is > 0 ? maxPages : o.MaxPages,
    };
}
