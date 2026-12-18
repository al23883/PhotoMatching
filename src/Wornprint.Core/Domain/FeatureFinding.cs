using System.Text.Json.Serialization;
using Wornprint.Core;

namespace Wornprint.Core.Domain;

public class FeatureFinding
{
    public int Id { get; set; }
    public int ComparisonId { get; set; }
    /// <summary>Economy pre-screen verdict (Likely / Possible / Unlikely) and its reason.</summary>
    public string? Prescreen { get; set; }
    public string? PrescreenReason { get; set; }

    [JsonIgnore] public Comparison? Comparison { get; set; }
    public int? ShirtFeatureId { get; set; }
    public ShirtFeature? ShirtFeature { get; set; }
    public FindingResult Result { get; set; }
    public string Certainty { get; set; } = "";  // Low / Medium / High
    public string Observation { get; set; } = "";
    /// <summary>
    /// The examiner's own wording of what was seen. Shown and printed instead of the AI's <see cref="Observation"/>, which
    /// is kept as it was (the side-by-side check reads and rewrites it, so it can't hold the examiner's words).
    /// </summary>
    public string? ExaminerObservation { get; set; }
    /// <summary>What was seen, as shown and printed: the examiner's wording when there is one, else the AI's.</summary>
    [JsonIgnore] public string Wording => ExaminerObservation ?? Observation;
    public double Weight { get; set; }
    /// <summary>Where the feature was checked in the match photo ("x,y,w,h" in 0-1000), if the model located it.</summary>
    public string? MatchBox { get; set; }
    public bool Rejected { get; set; }
    /// <summary>
    /// The examiner's own answer for this feature (Match / NoMatch / CantSee), set on the results page. When set it
    /// replaces the AI's reading, and the grading rules run on it. Null = the AI's answer stands.
    /// </summary>
    public Matching.FeatureAnswer? ExaminerAnswer { get; set; }
}
