using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Data;

/// <summary>One spider run: its progress, counts and why it ended. Log is only filled in when a single run is asked for.</summary>
public sealed record ApiScrapeRunResponse(int RunId, ScrapeRunStatus Status, bool FromScratch, string? StartedBy, DateTime StartedUtc,
    DateTime HeartbeatUtc, DateTime? FinishedUtc, int PagesTotal, int PagesFinished, int PagesFetched, int PagesSkipped, int PagesFailed,
    int RecordsAdded, int RecordsUpdated, int RecordsUnchanged, string? LastError, string? StopReason, string? Log);
