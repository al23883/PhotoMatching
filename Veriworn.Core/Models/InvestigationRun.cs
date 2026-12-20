using System.Text.Json.Serialization;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;

namespace Veriworn.Core.Models;

// ---------------------------------------------------------------------------
// An investigation: one shirt checked against one library, producing a report.
// ---------------------------------------------------------------------------

public class InvestigationRun
{
    public int Id { get; set; }
    /// <summary>The company the run belongs to (always its shirt's company).</summary>
    public int CompanyId { get; set; }
    /// <summary>The user who started this run.</summary>
    public string? OwnerId { get; set; }
    public int ShirtId { get; set; }
    [JsonIgnore] public Shirt? Shirt { get; set; }
    public int LibraryId { get; set; }
    [JsonIgnore] public ImageLibrary? Library { get; set; }
    public RunStatus Status { get; set; } = RunStatus.Queued;
    public string? StatusMessage { get; set; }
    public int TotalImages { get; set; }
    public int ScannedImages { get; set; }
    public int CandidateCount { get; set; }
    public int ComparedCount { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? StartedUtc { get; set; }
    public DateTime? FinishedUtc { get; set; }
    public string? Error { get; set; }
    /// <summary>JSON of <c>ReportResult</c>.</summary>
    public string? ReportJson { get; set; }
    /// <summary>
    /// The user's report builder choices (JSON, owned by the web app): which items go in the final report, renamed
    /// titles and rewritten text, extra provenance and the signature. Null until the builder is first saved.
    /// </summary>
    public string? ReportBuilderJson { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }

    /// <summary>
    /// Hash of everything the scan stage's answer depends on (shirt details, reference photos, prompt, model, effort).
    /// A later run with the same key reuses earlier scans of identical photos instead of paying for them again.
    /// </summary>
    public string? ScanKey { get; set; }
    /// <summary>Same idea for the comparison stage (adds the fingerprint features). Matching keys reuse comparisons.</summary>
    public string? CompareKey { get; set; }
    public int ReusedScans { get; set; }
    public int ReusedComparisons { get; set; }
    /// <summary>Economy mode: small-model batch scan and pre-screen, full comparison only for what survives.</summary>
    public bool Economy { get; set; }
    /// <summary>The main AI model chosen when the run was started (fingerprint, compare, report). Null = the configured default.</summary>
    public string? Model { get; set; }
    /// <summary>Started from scratch: nothing is reused from earlier runs; every photo is scanned and compared again.</summary>
    public bool FromScratch { get; set; }
    public int PrescreenedOut { get; set; }
    public int SleeveExcluded { get; set; }
    /// <summary>Photos that could not be scanned (so were not checked at all).</summary>
    public int FailedScans { get; set; }
    /// <summary>What this run cost in API usage (see <see cref="Pricing"/>).</summary>
    public decimal CostUsd { get; set; }
    /// <summary>Optional limit on what this run may spend; when reached, no more photos are scanned or compared.</summary>
    public decimal? CostCapUsd { get; set; }
    /// <summary>True when the run stopped early because it reached <see cref="CostCapUsd"/>.</summary>
    public bool CostCapReached { get; set; }

    public List<Sighting> Sightings { get; set; } = [];
}
