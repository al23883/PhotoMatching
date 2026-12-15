namespace Wornprint.Services.Models.Data;

/// <summary>The spider job: whether it is running, its latest run (with log), and the checkpoint queue's counts.</summary>
public sealed record ApiSpiderStatusResponse(bool Running, bool RunningHere, ApiScrapeRunResponse? LatestRun, int PagesTotal, int PagesPending,
    int PagesDone, int PagesSkipped, int PagesFailed, string UserAgent, double MinDelaySeconds, double MaxDelaySeconds);
