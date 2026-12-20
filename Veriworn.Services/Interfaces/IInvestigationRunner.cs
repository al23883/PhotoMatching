namespace Veriworn.Services.Interfaces;

/// <summary>Runs an investigation of a shirt against a photo library, end to end.</summary>
public interface IInvestigationRunner
{
    Task RunAsync(int runId, CancellationToken ct);

    /// <summary>Writes a finished run's report again from its existing comparisons. Its cost is added to the run.</summary>
    Task RewriteReportAsync(int runId, CancellationToken ct);
}
