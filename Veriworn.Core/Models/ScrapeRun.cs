using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

/// <summary>One run of the shirt-size spider (from the admin page or the console app), with its progress, counts and log.</summary>
public class ScrapeRun
{
    public int RunId { get; set; }
    public ScrapeRunStatus Status { get; set; }
    /// <summary>True when the run started from scratch (every page queued again) rather than from the checkpoint.</summary>
    public bool FromScratch { get; set; }
    public string? StartedBy { get; set; }
    public DateTime StartedUtc { get; set; } = DateTime.UtcNow;
    /// <summary>Updated after every page, so a run whose process died can be told from one still going.</summary>
    public DateTime HeartbeatUtc { get; set; } = DateTime.UtcNow;
    public DateTime? FinishedUtc { get; set; }
    /// <summary>Pages known to the spider, and how many of them are finished (done or skipped), across all runs.</summary>
    public int PagesTotal { get; set; }
    public int PagesFinished { get; set; }
    /// <summary>Pages fetched in this run.</summary>
    public int PagesFetched { get; set; }
    public int PagesSkipped { get; set; }
    public int PagesFailed { get; set; }
    public int RecordsAdded { get; set; }
    public int RecordsUpdated { get; set; }
    public int RecordsUnchanged { get; set; }
    public string? LastError { get; set; }
    /// <summary>Why the run ended, e.g. "Stopped by an admin", "403 Forbidden from the site".</summary>
    public string? StopReason { get; set; }
    public string? Log { get; set; }
}
