using System.Text.Json.Serialization;
using Wornprint.Core;

namespace Wornprint.Core.Domain;

/// <summary>Records that a photo was scanned in a run (even if no players were found), so the scan can be reused.</summary>
public class ImageScan
{
    public int Id { get; set; }
    public int RunId { get; set; }
    [JsonIgnore] public InvestigationRun? Run { get; set; }
    public int SourceImageId { get; set; }
    [JsonIgnore] public SourceImage? SourceImage { get; set; }
    public string ContentHash { get; set; } = "";
    public bool Succeeded { get; set; }
    /// <summary>Why the scan failed, when it did.</summary>
    public string? Error { get; set; }
    /// <summary>Set when this scan was copied from an earlier run rather than paid for.</summary>
    public int? ReusedFromRunId { get; set; }
}
