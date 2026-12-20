namespace Veriworn.Services.Interfaces;

/// <summary>Runs the shirt-size spider in the background of the API, one run at a time.</summary>
public interface ISpiderJob
{
    /// <summary>True while a run started by this API process is going.</summary>
    bool IsRunning { get; }

    /// <summary>Starts a run; false when one is already going here.</summary>
    bool Start(bool fromScratch, int? maxPages, string? startedBy);

    /// <summary>Asks the running run to stop after the request in flight; it saves its checkpoint first.</summary>
    bool Stop();

    /// <summary>Marks runs whose process stopped reporting as failed, so they do not look like they are still going.</summary>
    Task MarkDeadRunsAsync();
}
