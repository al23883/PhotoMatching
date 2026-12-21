using System.Text.Json.Serialization;
using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

/// <summary>One issue of a report: what was issued, when and by whom. Kept for good, so a re-grade never hides the past.</summary>
public class ShirtReportIssue
{
    public int Id { get; set; }
    public int ShirtReportId { get; set; }
    [JsonIgnore] public ShirtReport? Report { get; set; }
    public int Issue { get; set; }
    public DateTime IssuedUtc { get; set; }
    public ReportService Kind { get; set; }
    public Grade? Grade { get; set; }
    public SignatureResult? SignatureResult { get; set; }
    /// <summary>"Grade 9 · Signature: Authentic", as printed.</summary>
    public string Headline { get; set; } = "";
    public string SnapshotJson { get; set; } = "{}";
    public string? IssuedById { get; set; }
    public string SignerName { get; set; } = "";
    public string? SignerRole { get; set; }
    /// <summary>
    /// The signature image as signed on this version. Null when it wasn't kept: before December 2026 a re-issue deleted
    /// the one before it.
    /// </summary>
    public int? SignatureFileId { get; set; }
    public string? ReviewNote { get; set; }
    public int ImagesAnalysed { get; set; }
    public int ImagesLicensed { get; set; }
}
