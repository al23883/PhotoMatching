using Veriworn.Services.Interfaces;

namespace Veriworn.Tests.Support;

/// <summary>A spider that only remembers what it was asked.</summary>
public sealed class FakeSpiderJob : ISpiderJob
{
    public bool IsRunning { get; set; }
    public (bool FromScratch, int? MaxPages, string? By)? Started { get; private set; }
    public int DeadRunChecks { get; private set; }

    public bool Start(bool fromScratch, int? maxPages, string? startedBy)
    {
        if (IsRunning) return false;
        Started = (fromScratch, maxPages, startedBy);
        return IsRunning = true;
    }

    public bool Stop()
    {
        var was = IsRunning;
        IsRunning = false;
        return was;
    }

    public Task MarkDeadRunsAsync() { DeadRunChecks++; return Task.CompletedTask; }
}
