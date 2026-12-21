using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Imaging;

namespace Veriworn.Services.Matching;

/// <summary>
/// Which of a shirt's details are worth checking against a match photo, and in what order. What is the same on every
/// shirt of the kit is never checked, and where the badge, sponsor, name or number sits only when there is little else.
/// </summary>
public static class CheckList
{
    /// <summary>With this many marks, flaws or pattern details to check, alignment details are left out.</summary>
    public const int EnoughEvidence = EvidenceScorer.PhotoMatchFeatures;

    /// <summary>The details to check, marks and damage first. One a person added or verified is always checked.</summary>
    public static List<ShirtFeature> For(IEnumerable<ShirtFeature> features, bool patternVaries = true)
    {
        static bool ByPerson(ShirtFeature f) => f.CreatedByUser || f.UserVerified;
        var worth = features.Where(f => FeatureAreas.Of(f) != FeatureArea.KitDesign || ByPerson(f)).ToList();
        var enough = worth.Count(f => IsEvidence(f, patternVaries)) >= EnoughEvidence;
        return worth.Where(f => !enough || ByPerson(f) || !FeatureAreas.IsAlignment(f, patternVaries))
            .OrderBy(f => Rank(f, patternVaries)).ThenBy(f => f.Id).ToList();
    }

    /// <summary>A mark, damage, print flaw or random pattern: something that can tell this shirt from another copy.</summary>
    public static bool IsEvidence(ShirtFeature f, bool patternVaries = true) =>
        FeatureAreas.IsUnique(FeatureAreas.Of(f), patternVaries) && !FeatureAreas.IsAlignment(f, patternVaries);

    /// <summary>0 marks, 1 damage and flaws, 2 patterns, 3 details that never count, 4 alignment.</summary>
    public static int Rank(ShirtFeature f, bool patternVaries = true) =>
        FeatureAreas.IsAlignment(f, patternVaries) ? 4
        : !FeatureAreas.IsUnique(FeatureAreas.Of(f), patternVaries) ? 3
        : FeatureAreas.IsMud(FeatureAreas.Of(f)) ? 0
        : IsPattern(f) ? 2 : 1;

    public static bool IsPattern(ShirtFeature f) =>
        f.Category == FeatureCategory.PatternAlignment || FeatureAreas.Of(f) == FeatureArea.FabricPattern;

    /// <summary>
    /// Whether a random pattern detail was recorded around the logo, crest or sponsor. Only then is it worth showing the AI
    /// close-ups of those areas: otherwise they look the same on every shirt of the kit.
    /// </summary>
    public static bool PatternNearLandmarks(LandmarkSet? landmarks, IEnumerable<ShirtFeature> features, bool patternVaries = true) =>
        landmarks is { ImageId: { } image } && features.Any(f => f.RefImageId == image && IsPattern(f) && IsEvidence(f, patternVaries)
            && Boxes.Parse(f.RefBox) is { } box && landmarks.Regions().Any(r => Boxes.CentreNear(box, r.Region)));
}
