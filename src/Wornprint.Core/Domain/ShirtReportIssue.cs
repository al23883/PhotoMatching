using System.Text.Json.Serialization;

namespace Wornprint.Core.Domain;

/// <summary>One issue of a report: what was issued, when and by whom. Kept for good, so a re-grade never hides the past.</summary>
public class ShirtReportIssue
{
    public int Id { get; set; }
    public int ShirtReportId { get; set; }
    [JsonIgnore] public ShirtReport? Report { get; set; }
    public int Issue { get; set; }
    public DateTime IssuedUtc { get; set; }
    public Grading.ReportService Kind { get; set; }
    public Grading.Grade? Grade { get; set; }
    public Grading.SignatureResult? SignatureResult { get; set; }
    /// <summary>"Grade 9 · Signature: Authentic", as printed.</summary>
    public string Headline { get; set; } = "";
    public string SnapshotJson { get; set; } = "{}";
    public string? IssuedById { get; set; }
    public string SignerName { get; set; } = "";
    public string? SignerRole { get; set; }
    public string? ReviewNote { get; set; }
    public int ImagesAnalysed { get; set; }
    public int ImagesLicensed { get; set; }
}
