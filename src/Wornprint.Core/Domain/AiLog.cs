namespace Wornprint.Core.Domain;

/// <summary>
/// One request to the AI and its response, as sent and received (images are recorded as the file and crop they
/// came from, not their bytes). The trace columns say what the request was for, so any result can be followed back
/// to the exact exchange that produced it:
/// <list type="bullet">
/// <item>fingerprint: <see cref="ShirtId"/> (the shirt's features)</item>
/// <item>scan: <see cref="RunId"/> + <see cref="SourceImageId"/> (the run's ImageScan and Sightings for that photo)</item>
/// <item>prescreen, compare: <see cref="SightingId"/>; compare also <see cref="ComparisonId"/> once the comparison is saved</item>
/// <item>finecheck, locate: <see cref="ComparisonId"/> / <see cref="SightingId"/></item>
/// <item>report: <see cref="RunId"/> (the run's report)</item>
/// </list>
/// The ids are plain columns, not foreign keys, so the log outlives deleted shirts and runs.
/// </summary>
public class AiLog
{
    public long Id { get; set; }
    /// <summary>Groups the turns of one request (a request with zoom turns is several rows).</summary>
    public Guid CallId { get; set; }
    public int Turn { get; set; }
    /// <summary>Pipeline stage: fingerprint, scan, prescreen, compare, finecheck, locate, report.</summary>
    public string Stage { get; set; } = "";
    public string Model { get; set; } = "";
    /// <summary>"message" or "batch".</summary>
    public string Kind { get; set; } = "";
    public string? ItemId { get; set; }
    public string? BatchId { get; set; }
    public string? MessageId { get; set; }

    public int? CompanyId { get; set; }
    public int? ShirtId { get; set; }
    public int? RunId { get; set; }
    public int? SourceImageId { get; set; }
    public int? SightingId { get; set; }
    public int? ComparisonId { get; set; }

    public DateTime StartedUtc { get; set; }
    public int DurationMs { get; set; }
    public string RequestJson { get; set; } = "";
    public string? ResponseJson { get; set; }
    public string? StopReason { get; set; }
    public long InputTokens { get; set; }
    public long CacheReadTokens { get; set; }
    public long CacheWriteTokens { get; set; }
    public long OutputTokens { get; set; }
    public decimal CostUsd { get; set; }
    public string? Error { get; set; }
}
