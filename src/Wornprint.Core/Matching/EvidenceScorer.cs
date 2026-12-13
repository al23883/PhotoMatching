using Wornprint.Core.Domain;

namespace Wornprint.Core.Matching;

/// <param name="ByExaminer">The answer was set by the examiner on the results page, not read by the AI.</param>
/// <param name="SetByExaminer">The examiner chose this answer themselves (not a clear AI reading left ticked).</param>
public sealed record ScoredFinding(ShirtFeature Feature, FindingResult Result, string Certainty, string Observation, bool ByExaminer = false,
    bool SetByExaminer = false)
{
    public FeatureArea Area => FeatureAreas.Of(Feature);
    public FeatureAnswer Answer => FeatureAreas.Answer(Result, Certainty);
}

/// <param name="Verdict">Match (the photo counts as a match), NotMatch (ruled out, or not this player/shirt) or Inconclusive.</param>
/// <param name="Score">
/// Not a score out of 100 (the spec forbids those): the number of different unique features that match in this photo.
/// </param>
/// <param name="Weights">Per finding: 1 when it counts towards the match, -1 when it contradicts, 0 otherwise.</param>
/// <param name="Contradicted">A clear contradiction was found: the photo is ruled out (spec section 4).</param>
/// <param name="MatchedFeatureIds">The unique features that match.</param>
public sealed record ScoreOutcome(MatchVerdict Verdict, int Score, IReadOnlyList<double> Weights, string Explanation,
    bool Contradicted = false, IReadOnlyList<int>? MatchedFeatureIds = null);

/// <summary>
/// Decides whether one photo counts as a match, using only the fixed rules of the grading spec (section 4). The model
/// answers each feature; this class never weighs or scores, it only counts.
///
/// Each finding reads as Match / No match / Can't see (<see cref="FeatureAreas.Answer"/>: only clear readings count).
/// The photo is RULED OUT (NotMatch, contradicted) when:
///   - any compared permanent feature (placement, pattern, damage, or the standard kit design) is No match: one clear
///     contradiction is enough. A mark on the shirt that is missing in the photo never rules a photo out;
///   - or, on a shirt known to be unwashed, the photo shows a mark (mud, stain, blood) the shirt doesn't have.
/// It is NotMatch without being a contradiction when the comparison could not confirm the player/kit is in the photo,
/// or the sleeve lengths plainly differ (one of them is not this shirt, so the photo says nothing about it).
/// The photo COUNTS AS A MATCH when at least 2 different unique features match, at least one of them not mud (a
/// matching mark can count, but never on its own), and nothing contradicts.
/// Anything else is Inconclusive.
/// Whether the photo's game and date are confirmed is checked per game (<see cref="GameScorer"/>).
/// </summary>
public static class EvidenceScorer
{
    public static double CertaintyFactor(string certainty) => certainty switch
    {
        "High" => 1.0,
        "Medium" => 0.7,
        _ => 0.4,
    };

    /// <summary>True when the reference and photographed shirts are plainly different sleeve lengths.</summary>
    public static bool SleeveLengthMismatch(string? reference, string? observed) => Sleeves.Mismatch(reference, observed);

    /// <summary>Unique features a photo needs to count as a match.</summary>
    public const int PhotoMatchFeatures = 2;

    /// <param name="patternVaries">Whether fabric-pattern features are unique for this kit (<see cref="Shirt.PatternVaries"/>).</param>
    /// <param name="washed">The examiner's answer; null until given. Mud only counts on unwashed shirts.</param>
    /// <param name="marksMissingOnShirt">Marks seen in the photo that the shirt doesn't have (mud, stains, blood).</param>
    public static ScoreOutcome Score(IReadOnlyList<ScoredFinding> findings, bool sightingConfirmed, bool sleeveLengthMismatch = false,
        bool patternVaries = true, bool? washed = null, int marksMissingOnShirt = 0)
    {
        var weights = new double[findings.Count];
        var matched = new List<ScoredFinding>();
        var contradictions = new List<ScoredFinding>();
        var reasons = new List<string>();

        for (var i = 0; i < findings.Count; i++)
        {
            var f = findings[i];
            var area = f.Area;
            switch (f.Answer)
            {
                case FeatureAnswer.Match when FeatureAreas.IsUnique(area, patternVaries, washed):
                    matched.Add(f);
                    weights[i] = 1;
                    break;
                case FeatureAnswer.NoMatch when area is not FeatureArea.NotCompared && !FeatureAreas.IsMud(area):
                    contradictions.Add(f);
                    weights[i] = -1;
                    break;
            }
        }

        // The same feature can only count once even if the model answered it twice.
        var matchedIds = matched.Select(f => f.Feature.Id).Distinct().ToList();
        var nonMud = matched.Where(f => !FeatureAreas.IsMud(f.Area)).Select(f => f.Feature.Id).Distinct().Count();
        var missingMarkContradiction = washed == false && marksMissingOnShirt > 0;
        // A photo of someone else, or of a different shirt (other sleeve length), says nothing about this shirt, so
        // its disagreements are not contradictions.
        var contradicted = sightingConfirmed && !sleeveLengthMismatch && (contradictions.Count > 0 || missingMarkContradiction);

        var seen = findings.Count(f => f.Answer != FeatureAnswer.CantSee);
        reasons.Add($"{seen} of {findings.Count} features could be seen clearly in this photo.");
        reasons.Add(matchedIds.Count == 0 ? "No unique features match."
            : $"{matchedIds.Count} unique feature(s) match ({nonMud} not mud or stains): " +
              string.Join(", ", matched.Select(f => $"#{f.Feature.Id} {FeatureAreas.Label(f.Area)}").Distinct()) + ".");

        MatchVerdict verdict;
        if (!sightingConfirmed)
        {
            verdict = MatchVerdict.NotMatch;
            reasons.Add("Not used: the comparison could not confirm the claimed player and kit are in this photo.");
        }
        else if (sleeveLengthMismatch)
        {
            verdict = MatchVerdict.NotMatch;
            reasons.Add("Not used: the sleeve length differs from your shirt (a short sleeve over a base layer counts as short), so this is a different shirt.");
        }
        else if (contradicted)
        {
            verdict = MatchVerdict.NotMatch;
            foreach (var c in contradictions)
                reasons.Add($"Ruled out: {FeatureAreas.Label(c.Area)} (#{c.Feature.Id}) does not match - {c.Observation}");
            if (missingMarkContradiction)
                reasons.Add($"Ruled out: the photo shows {marksMissingOnShirt} mark(s) that your unwashed shirt does not have.");
        }
        else if (matchedIds.Count >= PhotoMatchFeatures && nonMud >= 1)
        {
            verdict = MatchVerdict.Match;
            reasons.Add($"Counts as a match: at least {PhotoMatchFeatures} unique features match and nothing contradicts.");
        }
        else
        {
            verdict = MatchVerdict.Inconclusive;
            reasons.Add(matchedIds.Count >= PhotoMatchFeatures
                ? "Not a match: mud and stains can count, but never on their own; at least one placement, pattern or damage feature must match."
                : $"Not a match: fewer than {PhotoMatchFeatures} unique features match.");
        }

        return new ScoreOutcome(verdict, matchedIds.Count, weights, string.Join("\n", reasons), contradicted, matchedIds);
    }
}
