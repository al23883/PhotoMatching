using System.Text.Json.Serialization;

namespace Wornprint.Core.Domain;

/// <summary>
/// A shirt's issued authentication report. A human signs off every report before it is issued; once issued, the
/// report is frozen (<see cref="SnapshotJson"/>), so later edits to the answers never change what the customer holds.
/// One per shirt: a re-grade re-issues under the same <see cref="Reference"/>.
/// </summary>
public class ShirtReport
{
    public int Id { get; set; }
    public int ShirtId { get; set; }
    [JsonIgnore] public Shirt? Shirt { get; set; }
    public int CompanyId { get; set; }
    /// <summary>E.g. TM-000055. Unique, and never changes once given.</summary>
    public string Reference { get; set; } = "";
    /// <summary>The run whose photos were graded.</summary>
    public int? RunId { get; set; }
    /// <summary>JSON <see cref="Grading.GradingReport"/> exactly as issued.</summary>
    public string SnapshotJson { get; set; } = "{}";
    public Grading.Grade? Grade { get; set; }
    public DateTime IssuedUtc { get; set; } = DateTime.UtcNow;
    public string? IssuedById { get; set; }
    /// <summary>The authenticator's full name and role as printed on the report.</summary>
    public string SignerName { get; set; } = "";
    public string? SignerRole { get; set; }
    /// <summary>A copy of the signature image as signed, so the issued report never changes if the signer edits theirs.</summary>
    [JsonIgnore] public byte[]? SignatureImage { get; set; }
    public string? SignatureContentType { get; set; }
    /// <summary>Set when the report was issued despite human-review flags: what the reviewer decided.</summary>
    public string? ReviewNote { get; set; }
    /// <summary>Photos analysed for this report and photos shown in it (the ones that must be licensed): spec section 7.</summary>
    public int ImagesAnalysed { get; set; }
    public int ImagesLicensed { get; set; }
    /// <summary>Full authentication or quick opinion, as last issued.</summary>
    public Grading.ReportService Kind { get; set; }
    /// <summary>The signature add-on's result as last issued.</summary>
    public Grading.SignatureResult? SignatureResult { get; set; }
    /// <summary>Every issue under this reference, oldest first: a re-grade replaces the current report but the history stays.</summary>
    public List<ShirtReportIssue> Issues { get; set; } = [];

    /// <summary>How many times the report has been issued under this reference (1 for the first issue).</summary>
    public int Issue { get; set; } = 1;
}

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
