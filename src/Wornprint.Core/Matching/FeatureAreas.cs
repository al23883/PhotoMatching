using Wornprint.Core.Domain;

namespace Wornprint.Core.Matching;

/// <summary>The three answers the grading spec allows for each compared feature (section 4). No other answers.</summary>
public enum FeatureAnswer { Match, NoMatch, CantSee }

/// <summary>
/// The fixed comparison areas of the grading spec (section 3) and the rules that hang off them: which features are
/// unique, which are permanent, and how a stored finding reads as Match / No match / Can't see.
/// </summary>
public static class FeatureAreas
{
    /// <summary>The feature's area: as set, or derived from its category for features fingerprinted before areas existed.</summary>
    public static FeatureArea Of(ShirtFeature f) => f.Area ?? FromCategory(f.Category, f.Region);

    /// <summary>
    /// The default area for a category. Sponsor prints go to the back sponsor only when their region says "back";
    /// creases, stitching, collars and general wear are outside the spec's list and are not compared.
    /// </summary>
    public static FeatureArea FromCategory(FeatureCategory category, string? region = null) => category switch
    {
        FeatureCategory.BadgeOrCrest => FeatureArea.CrestPlacement,
        FeatureCategory.SponsorPrint when region?.Contains("back", StringComparison.OrdinalIgnoreCase) == true => FeatureArea.BackSponsorPlacement,
        FeatureCategory.SponsorPrint => FeatureArea.FrontSponsorPlacement,
        FeatureCategory.SleevePatch => FeatureArea.SleeveSponsorAndPatchPlacement,
        FeatureCategory.NamePlacement or FeatureCategory.NumberPlacement or FeatureCategory.LetteringDefect => FeatureArea.NameAndNumberPrint,
        FeatureCategory.PatternAlignment => FeatureArea.FabricPattern,
        FeatureCategory.MudOrStain => FeatureArea.MudAndStains,
        FeatureCategory.DamageOrRepair => FeatureArea.RipsPullsAndHoles,
        _ => FeatureArea.NotCompared,
    };

    /// <summary>Human wording for an area, used in captions ("Crest placement: matches").</summary>
    public static string Label(FeatureArea a) => a switch
    {
        FeatureArea.CrestPlacement => "Crest placement",
        FeatureArea.FrontSponsorPlacement => "Front sponsor placement",
        FeatureArea.BackSponsorPlacement => "Back sponsor placement",
        FeatureArea.SleeveSponsorAndPatchPlacement => "Sleeve sponsor and patch placement",
        FeatureArea.NameAndNumberPrint => "Name and number print",
        FeatureArea.FabricPattern => "Fabric pattern",
        FeatureArea.RipsPullsAndHoles => "Rips, pulls and holes",
        FeatureArea.DamagedOrPeelingPrint => "Damaged or peeling patches and prints",
        FeatureArea.MudAndStains => "Mud and stains",
        FeatureArea.KitDesign => "Kit design",
        _ => "Other detail",
    };

    /// <summary>
    /// Unique features can count towards a photo match; standard ones only check nothing contradicts. Fabric pattern
    /// is unique only when it varies shirt to shirt, and mud only on a shirt that hasn't been washed. When washing
    /// hasn't been answered yet, mud is treated as unique so the run can still show what lines up.
    /// </summary>
    public static bool IsUnique(FeatureArea a, bool patternVaries = true, bool? washed = null) => a switch
    {
        FeatureArea.KitDesign or FeatureArea.NotCompared => false,
        FeatureArea.FabricPattern => patternVaries,
        FeatureArea.MudAndStains => washed != true,
        _ => true,
    };

    /// <summary>Mud and stains come and go; everything else unique (placement, pattern, damage) is permanent.</summary>
    public static bool IsMud(FeatureArea a) => a == FeatureArea.MudAndStains;

    /// <summary>
    /// The spec's answer for a stored finding. Only a clear reading (Medium or High certainty) counts either way:
    /// a soft, blurred or blocked view is "Can't see", never "No match", and by the no-rounding-up rule a borderline
    /// agreement is "Can't see" too, never "Match". A finding the examiner removed is "Can't see".
    /// </summary>
    /// <summary>
    /// Whether a detail counts as confirmed by the examiner. Details are confirmed by default: every clear reading
    /// (matches or doesn't) of a specific detail stands as confirmed until the examiner unticks it on the results page
    /// (which removes it). An answer the examiner set is always confirmed. Kit-design details prove nothing, and mud or
    /// stain marks are confirmed one by one (they decide 10★), so neither is confirmed by default.
    /// </summary>
    public static bool IsConfirmed(FeatureFinding f, FeatureArea area) =>
        !f.Rejected && (f.ExaminerAnswer is FeatureAnswer.Match or FeatureAnswer.NoMatch
            || (area is not (FeatureArea.KitDesign or FeatureArea.NotCompared or FeatureArea.MudAndStains)
                && AnswerOf(f) is FeatureAnswer.Match or FeatureAnswer.NoMatch));

    /// <summary>A stored finding's answer: the examiner's own when they set one, otherwise as <see cref="Answer"/> reads it.</summary>
    public static FeatureAnswer AnswerOf(FeatureFinding f) => f.ExaminerAnswer ?? Answer(f.Result, f.Certainty, f.Rejected);

    public static FeatureAnswer Answer(FindingResult result, string? certainty, bool rejected = false) =>
        rejected ? FeatureAnswer.CantSee : result switch
        {
            FindingResult.Consistent when certainty is "High" or "Medium" => FeatureAnswer.Match,
            FindingResult.Inconsistent when certainty is "High" or "Medium" => FeatureAnswer.NoMatch,
            _ => FeatureAnswer.CantSee,
        };
}
