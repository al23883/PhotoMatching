using Veriworn.Core.Enum;
using Veriworn.Core.Models;

namespace Veriworn.Services.Matching;

/// <summary>
/// Decides whether one photo counts as a match, using only the fixed rules of the grading spec (section 4). The model
/// answers each feature; this class never weighs or scores, it only counts.
///
/// Each finding reads as Match / No match / Can't see (<see cref="FeatureAreas.Answer"/>: only clear readings count), or
/// Partial when the examiner says so: seen, but it counts neither for nor against the photo.
/// The photo is RULED OUT (NotMatch, contradicted) when:
///   - any compared permanent feature (pattern, damage, print flaws, or the standard kit design) is No match: one clear
///     contradiction is enough. A mark on the shirt that is missing in the photo never rules a photo out;
///   - at least 2 alignment details (<see cref="FeatureAreas.IsAlignment"/>) are No match, or the examiner set one to No
///     match. A single alignment detail the AI reads as different is not enough;
///   - or, on a shirt known to be unwashed, the photo shows a mark (mud, stain, blood) the shirt doesn't have.
/// It is NotMatch without being a contradiction when the comparison could not confirm the player/kit is in the photo,
/// the sleeve lengths plainly differ, or only one of the shirts has a Remembrance poppy on its front (it is not this
/// shirt, so the photo says nothing about it).
/// The photo COUNTS AS A MATCH when at least 2 different unique features match, at least one of them not mud (a
/// matching mark can count, but never on its own), and nothing contradicts. Alignment details count for less: together
/// they make one feature at most (<see cref="FeatureAreas.CountUnique"/>), so they never make a match by themselves.
/// Anything else is Inconclusive.
/// Whether the photo's game is named is checked per game (<see cref="GameScorer"/>).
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

    /// <summary>What one alignment detail weighs against a mark, flaw or pattern detail.</summary>
    public const double AlignmentWeight = 0.5;

    /// <param name="patternVaries">Whether fabric-pattern features are unique for this kit (<see cref="Shirt.PatternVaries"/>).</param>
    /// <param name="washed">The examiner's answer; null until given. Mud only counts on unwashed shirts.</param>
    /// <param name="marksMissingOnShirt">Marks seen in the photo that the shirt doesn't have (mud, stains, blood).</param>
    /// <param name="poppyMismatch">Only one of the two shirts has a Remembrance poppy (see <see cref="Poppies"/>).</param>
    public static ScoreOutcome Score(IReadOnlyList<ScoredFinding> findings, bool sightingConfirmed, bool sleeveLengthMismatch = false,
        bool patternVaries = true, bool? washed = null, int marksMissingOnShirt = 0, bool poppyMismatch = false)
    {
        var weights = new double[findings.Count];
        var matched = new List<ScoredFinding>();
        var contradictions = new List<ScoredFinding>();
        var reasons = new List<string>();

        for (var i = 0; i < findings.Count; i++)
        {
            var f = findings[i];
            var area = f.Area;
            var weight = FeatureAreas.IsAlignment(f.Feature, patternVaries) ? AlignmentWeight : 1;
            switch (f.Answer)
            {
                case FeatureAnswer.Match when FeatureAreas.IsUnique(area, patternVaries, washed):
                    matched.Add(f);
                    weights[i] = weight;
                    break;
                case FeatureAnswer.NoMatch when area is not FeatureArea.NotCompared && !FeatureAreas.IsMud(area):
                    contradictions.Add(f);
                    weights[i] = -weight;
                    break;
            }
        }

        // The same feature can only count once even if the model answered it twice.
        var matchedIds = matched.Select(f => f.Feature.Id).Distinct().ToList();
        var count = FeatureAreas.CountUnique(matched.Select(f => f.Feature), patternVaries);
        var nonMud = FeatureAreas.CountUnique(matched.Where(f => !FeatureAreas.IsMud(f.Area)).Select(f => f.Feature), patternVaries);
        var alignment = matched.Where(f => FeatureAreas.IsAlignment(f.Feature, patternVaries)).Select(f => f.Feature.Id).Distinct().Count();
        // One alignment detail read as different is not enough to rule a photo out, unless the examiner said so.
        var weakMismatches = contradictions.Where(f => !f.SetByExaminer && FeatureAreas.IsAlignment(f.Feature, patternVaries)).ToList();
        if (contradictions.Where(f => FeatureAreas.IsAlignment(f.Feature, patternVaries)).Select(f => f.Feature.Id).Distinct().Count() < FeatureAreas.AlignmentGroup)
            contradictions.RemoveAll(weakMismatches.Contains);
        else weakMismatches.Clear();
        var missingMarkContradiction = washed == false && marksMissingOnShirt > 0;
        // A photo of someone else, or of a different shirt (other sleeve length, or a poppy on only one), says nothing about this shirt, so
        // its disagreements are not contradictions.
        var contradicted = sightingConfirmed && !sleeveLengthMismatch && !poppyMismatch && (contradictions.Count > 0 || missingMarkContradiction);

        var seen = findings.Count(f => f.Answer != FeatureAnswer.CantSee);
        reasons.Add($"{seen} of {findings.Count} features could be seen clearly in this photo.");
        reasons.Add(matchedIds.Count == 0 ? "None of your shirt's unique features could be matched here."
            : $"{PlainEnglish.Count(count, "unique feature")} {(count == 1 ? "counts" : "count")} towards a match ({nonMud} not mud or stains): " +
              string.Join(", ", matched.Select(f => $"#{f.Feature.Id} {FeatureAreas.Label(f.Area)}").Distinct()) + ".");
        if (alignment > 0)
            reasons.Add(alignment < FeatureAreas.AlignmentGroup
                ? "One of these only shows where a badge or print sits, which doesn't count on its own."
                : $"{alignment} of these only show where badges and prints sit: together they count as one feature.");
        foreach (var f in weakMismatches)
            reasons.Add($"{FeatureAreas.Label(f.Area)} (#{f.Feature.Id}) looks different, but one alignment detail alone doesn't rule a photo out.");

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
        else if (poppyMismatch)
        {
            verdict = MatchVerdict.NotMatch;
            reasons.Add("Not used: only one of the shirts has a Remembrance poppy on the front (yours or the one in this photo), so this is a different shirt.");
        }
        else if (contradicted)
        {
            verdict = MatchVerdict.NotMatch;
            foreach (var c in contradictions)
                reasons.Add($"Ruled out: {FeatureAreas.Label(c.Area)} (#{c.Feature.Id}) doesn't match. {c.Observation}");
            if (missingMarkContradiction)
                reasons.Add($"Ruled out: the photo shows {PlainEnglish.Count(marksMissingOnShirt, "mark")} that your unwashed shirt doesn't have.");
        }
        else if (count >= PhotoMatchFeatures && nonMud >= 1)
        {
            verdict = MatchVerdict.Match;
            reasons.Add($"Counts as a match: at least {PhotoMatchFeatures} unique features match and nothing contradicts.");
        }
        else
        {
            verdict = MatchVerdict.Inconclusive;
            reasons.Add(count >= PhotoMatchFeatures
                ? "Not a match: mud and stains can count, but never on their own; at least one pattern, damage or print detail must match too."
                : $"Not a match: fewer than {PhotoMatchFeatures} unique features match.");
        }

        return new ScoreOutcome(verdict, count, weights, string.Join("\n", reasons), contradicted, matchedIds);
    }
}
