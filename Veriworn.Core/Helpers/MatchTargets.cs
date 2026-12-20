namespace Veriworn.Core.Helpers;

/// <summary>
/// Optional hints an examiner can set on a shirt to tell the fingerprint stage which kinds of
/// identifying detail to concentrate on. They only steer emphasis: every feature is still recorded,
/// ticking some just tells the analyser to look especially hard there. The keys are stored on the
/// shirt (comma-separated) and must stay in step with the list the web form offers.
/// </summary>
public static class MatchTargets
{
    public readonly record struct Target(string Key, string Label, string Guidance);

    public static readonly IReadOnlyList<Target> All =
    [
        new("patterns", "Patterns on shirt",
            "the placement of the body fabric's tonal, jacquard or sublimated pattern relative to the sponsor, crest and manufacturer logo"),
        new("badgeSponsor", "Alignment of badge & sponsor",
            "the exact position, alignment and tilt of the crest/badge and of the sponsor print"),
        new("namesetNumbers", "Alignment of namesets & numbers",
            "the exact position, spacing, height and tilt of the name and number, and where they cut across seams, stripes or the pattern"),
        new("mud", "Mud & stains",
            "mud, grass and pitch stains, blood and other match-specific marks"),
        new("creases", "Creases & folds",
            "packaging and fold creases, pull lines and other wear creases"),
        new("pressFlaws", "Heat-press & lettering flaws",
            "heat-press defects: lifted edges, bubbles, misaligned or wavy letters and stray film"),
        new("patches", "Sleeve patches",
            "the position and alignment of sleeve patches and competition badges"),
        new("stitching", "Stitching & seams",
            "stitching irregularities and where the fabric pattern meets the seams"),
        new("damage", "Damage & repairs",
            "tears, holes, snags and visible repairs"),
        new("wear", "Fabric wear & pilling",
            "pilling, bobbling and worn or discoloured areas"),
        new("collar", "Collar & cuffs",
            "the construction, shape and any defects of the collar and cuffs"),
    ];

    /// <summary>Guidance sentences for the keys stored on a shirt, skipping any that are unknown.</summary>
    public static IEnumerable<string> GuidanceFor(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv)) yield break;
        foreach (var key in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var target = All.FirstOrDefault(t => t.Key == key);
            if (target.Key is not null) yield return target.Guidance;
        }
    }

    /// <summary>Keeps only keys we recognise, in the canonical order, and joins them for storage.</summary>
    public static string? Normalize(IEnumerable<string>? keys)
    {
        if (keys is null) return null;
        var set = keys.Where(k => !string.IsNullOrWhiteSpace(k)).Select(k => k.Trim()).ToHashSet();
        var kept = All.Where(t => set.Contains(t.Key)).Select(t => t.Key).ToList();
        return kept.Count == 0 ? null : string.Join(",", kept);
    }
}
