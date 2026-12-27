using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

/// <summary>
/// One identifying characteristic of the physical shirt. Built by the vision model from the
/// reference photos, and editable by a human (who can add features the model missed).
/// </summary>
public class ShirtFeature
{
    public int Id { get; set; }
    public int ShirtId { get; set; }
    [JsonIgnore] public Shirt? Shirt { get; set; }
    public FeatureCategory Category { get; set; }
    public Permanence Permanence { get; set; }
    /// <summary>Where on the shirt, described relative to fixed landmarks (seams, collar, badge, lettering).</summary>
    public string Region { get; set; } = "";
    public string Description { get; set; } = "";
    /// <summary>1 = common to every shirt of this kit, 5 = effectively unique to this shirt.</summary>
    public int Distinctiveness { get; set; } = 3;
    /// <summary>Comma-separated <see cref="ShirtView"/> names the feature can be checked from.</summary>
    public string BestViews { get; set; } = "";
    public bool CreatedByUser { get; set; }
    public bool UserVerified { get; set; }
    public bool Disabled { get; set; }
    /// <summary>Replaced by a newer fingerprint but kept because earlier reports refer to it. Never used for matching.</summary>
    public bool Archived { get; set; }
    /// <summary>The reference photo (ShirtImage id) where the feature is clearest, and its box there ("x,y,w,h" in 0-1000).</summary>
    public int? RefImageId { get; set; }
    public string? RefBox { get; set; }
    /// <summary>
    /// Which of the grading spec's fixed comparison areas this feature belongs to. Null on features from before areas
    /// existed: <c>FeatureAreas.Of</c> then derives it from the category.
    /// </summary>
    public FeatureArea? Area { get; set; }
    /// <summary>The first of the details that record this same mark, when several do (worked out by <c>SameMarks</c>, never saved).</summary>
    [NotMapped, JsonIgnore] public int? MarkId { get; set; }
    /// <summary>What this detail counts as: details of one mark share it, so they count once.</summary>
    [NotMapped, JsonIgnore] public int Mark => MarkId ?? Id;
}
