using Wornprint.Core.Domain;

namespace Wornprint.Core.Matching;

public sealed record ScoredFinding(ShirtFeature Feature, FindingResult Result, string Certainty, string Observation);

public sealed record ScoreOutcome(MatchVerdict Verdict, int Score, IReadOnlyList<double> Weights, string Explanation);

/// <summary>
/// Turns the model's per-feature findings into a verdict and a 0-100 score using fixed, documented rules,
/// so every verdict can be traced back to the features that caused it (the model never sets the score).
///
/// Weight of a finding = distinctiveness (1-5) x certainty (Low 0.4, Medium 0.7, High 1.0).
///   Agreement on a design-level feature (distinctiveness 1-2: the kit simply has a sponsor, badge, patch) counts for
///   nothing - only details of the individual shirt can prove a match.
///   Consistent    : adds weight x permanence factor (Permanent 1.0, SemiPermanent 0.6, MatchSpecific 0.8) to support.
///   Inconsistent  : Permanent adds 2 x weight to contradiction; SemiPermanent 0.5 x weight;
///                   MatchSpecific nothing (mud differs between matches and minutes).
///                   Low-certainty disagreements count for nothing: they are borderline calls (often a small
///                   measurement against a low-resolution reference) that flip between runs. They are listed as
///                   "unresolved" for an examiner to check, and they stop a photo being called a confirmed Match.
///   NotVisible    : ignored.
/// "Distinctive permanent agreements" (used by the verdict rules below) are Consistent findings on Permanent features
/// of distinctiveness >= 3 with Medium or High certainty. A Low-certainty agreement still adds its small weight to
/// support but is never one of the agreements a verdict rests on, mirroring how Low disagreements are treated.
/// Neighbouring features (boxed close together on the same reference photo) form one area of the shirt: one close
///   look can agree with all of them, so they aren't independent. In each area the strongest agreement counts in
///   full and the rest count half, and the verdict rules below count AREAS that agree, not features.
/// Score = support / (support + contradiction + 4). The +4 means a couple of weak agreements can't score highly.
/// Verdict:
///   NotMatch      : sighting not confirmed, OR the shirts are plainly different sleeve lengths (short, or short over a base layer, vs long),
///                   OR a Permanent feature with distinctiveness >= 4 is Inconsistent with Medium/High certainty
///                   (an exclusion), OR contradiction exceeds support.
///   Match         : score >= 75 and at least 3 Permanent features of distinctiveness >= 3 agree, with High certainty
///                   on 2+, and no unresolved disagreement on a distinctive (>= 3) permanent feature.
///   ProbableMatch : score >= 50 and at least 2 Permanent features of distinctiveness >= 3 agree.
///   Inconclusive  : anything else (typically too little visible).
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

    /// <summary>What a second, third... agreement in the same area of the shirt counts for.</summary>
    public const double NeighbourFactor = 0.5;

    /// <summary>
    /// Features whose boxes on the same reference photo have centres this close (thousandths of the photo) are in
    /// the same area: roughly a sponsor letter or two apart on a typical front shot.
    /// </summary>
    public const double NeighbourDistance = 60;

    /// <summary>
    /// Groups the findings into areas of the shirt: features located on the same reference photo close together
    /// share an area (and so do their neighbours' neighbours). A feature with no location is an area of its own.
    /// </summary>
    internal static int[] AreasOf(IReadOnlyList<ScoredFinding> findings)
    {
        var parent = Enumerable.Range(0, findings.Count).ToArray();
        int Root(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }

        var centres = findings.Select(f => f.Feature.RefImageId is { } img && Vision.Boxes.Parse(f.Feature.RefBox) is { } b
            ? (Image: img, X: b[0] + b[2] / 2.0, Y: b[1] + b[3] / 2.0) : ((int Image, double X, double Y)?)null).ToArray();
        for (var i = 0; i < findings.Count; i++)
            for (var j = i + 1; j < findings.Count; j++)
                if (centres[i] is { } a && centres[j] is { } c && a.Image == c.Image
                    && Math.Sqrt((a.X - c.X) * (a.X - c.X) + (a.Y - c.Y) * (a.Y - c.Y)) < NeighbourDistance)
                    parent[Root(i)] = Root(j);
        return Enumerable.Range(0, findings.Count).Select(Root).ToArray();
    }

    public static ScoreOutcome Score(IReadOnlyList<ScoredFinding> findings, bool sightingConfirmed, bool sleeveLengthMismatch = false)
    {
        double support = 0, contradiction = 0;
        var weights = new double[findings.Count];
        var reasons = new List<string>();
        var exclusions = new List<ScoredFinding>();
        var unresolved = new List<ScoredFinding>();
        var area = AreasOf(findings);
        var agreements = new List<(int Index, double Weight)>();
        var strongAreas = new HashSet<int>();
        var highCertaintyAreas = new HashSet<int>();

        for (var i = 0; i < findings.Count; i++)
        {
            var f = findings[i];
            var d = Math.Clamp(f.Feature.Distinctiveness, 1, 5);
            var w = d * CertaintyFactor(f.Certainty);
            double applied = 0;

            switch (f.Result)
            {
                case FindingResult.Consistent when d <= 2:
                    // Design-level (the shirt has a sponsor, a badge, a patch): every shirt of the kit agrees, so it
                    // proves nothing about this individual shirt and earns no support.
                    break;

                case FindingResult.Consistent:
                    // Added to support below, once agreements in the same area have been weighed together.
                    agreements.Add((i, w * f.Feature.Permanence switch
                    {
                        Permanence.Permanent => 1.0,
                        Permanence.SemiPermanent => 0.6,
                        _ => 0.8,
                    }));
                    // A low-certainty agreement still adds (a little) support, but it is the same kind of borderline
                    // call as a low-certainty disagreement, so it can't be one of the agreements a verdict rests on.
                    if (f.Feature.Permanence == Permanence.Permanent && d >= 3 && f.Certainty is "High" or "Medium")
                    {
                        strongAreas.Add(area[i]);
                        if (f.Certainty == "High") highCertaintyAreas.Add(area[i]);
                    }
                    break;

                case FindingResult.Inconsistent when f.Certainty is not ("High" or "Medium"):
                    // Borderline call: not counted against the photo, but flagged.
                    if (f.Feature.Permanence != Permanence.MatchSpecific) unresolved.Add(f);
                    break;

                case FindingResult.Inconsistent:
                    applied = f.Feature.Permanence switch
                    {
                        Permanence.Permanent => 2.0 * w,
                        Permanence.SemiPermanent => 0.5 * w,
                        _ => 0,
                    };
                    contradiction += applied;
                    if (f.Feature.Permanence == Permanence.Permanent && d >= 4)
                        exclusions.Add(f);
                    break;
            }
            weights[i] = Math.Round(-applied, 2);
        }

        // Neighbouring details are often checked in one close look (three pattern details beside the same sponsor
        // letters), so their agreements aren't independent. In each area the strongest agreement counts in full and
        // the others count half; and the verdict rules count areas, not details. Disagreements are never reduced.
        var halved = 0;
        foreach (var inArea in agreements.GroupBy(a => area[a.Index]))
        {
            var first = true;
            foreach (var (index, weight) in inArea.OrderByDescending(a => a.Weight))
            {
                var counted = first ? weight : weight * NeighbourFactor;
                if (!first) halved++;
                first = false;
                support += counted;
                weights[index] = Math.Round(counted, 2);
            }
        }
        int strongPermanentAgreements = strongAreas.Count, highCertaintyStrongAgreements = highCertaintyAreas.Count;

        var score = (int)Math.Round(100 * support / (support + contradiction + 4));
        var visible = findings.Count(f => f.Result != FindingResult.NotVisible);
        var blocksMatch = unresolved.Any(u => u.Feature.Permanence == Permanence.Permanent && u.Feature.Distinctiveness >= 3);

        reasons.Add($"{visible} of {findings.Count} features could be checked in this photo.");
        reasons.Add($"Support {support:0.0} vs contradiction {contradiction:0.0} gives a score of {score}/100.");
        reasons.Add($"{strongPermanentAgreements} distinctive permanent feature(s) agree ({highCertaintyStrongAgreements} with high certainty), " +
                    "counting features in the same small area of the shirt once.");
        if (halved > 0)
            reasons.Add($"{halved} agreeing feature(s) sit right beside a stronger one, so they count half: one close look can agree with several neighbouring details.");
        if (unresolved.Count > 0)
            reasons.Add($"Unresolved (low-certainty disagreement, not counted - check by eye): " +
                        string.Join(", ", unresolved.Select(u => $"#{u.Feature.Id} {u.Feature.Category}")) + ".");

        MatchVerdict verdict;
        if (!sightingConfirmed)
        {
            verdict = MatchVerdict.NotMatch;
            reasons.Add("Excluded: the comparison could not confirm the target player/kit is in this photo.");
        }
        else if (sleeveLengthMismatch)
        {
            verdict = MatchVerdict.NotMatch;
            reasons.Add("Excluded: the shirt's sleeve length differs from the shirt in this photo (one is short-sleeved, the other long-sleeved; a short sleeve over a base layer still counts as short-sleeved), so it cannot be the same physical shirt.");
        }
        else if (exclusions.Count > 0)
        {
            verdict = MatchVerdict.NotMatch;
            foreach (var e in exclusions)
                reasons.Add($"Excluded by permanent feature #{e.Feature.Id} ({e.Feature.Category}): {e.Observation}");
        }
        else if (contradiction > support)
        {
            verdict = MatchVerdict.NotMatch;
            reasons.Add("Not a match: contradicting evidence outweighs supporting evidence.");
        }
        else if (score >= 75 && strongPermanentAgreements >= 3 && highCertaintyStrongAgreements >= 2 && !blocksMatch)
        {
            verdict = MatchVerdict.Match;
            reasons.Add("Match: several distinctive permanent features agree, at least two with high certainty, and nothing contradicts.");
        }
        else if (score >= 50 && strongPermanentAgreements >= 2)
        {
            verdict = MatchVerdict.ProbableMatch;
            reasons.Add(blocksMatch && score >= 75
                ? "Probable match: strong agreement, but an unresolved disagreement on a distinctive feature must be checked before calling it a match."
                : "Probable match: distinctive permanent features agree but not enough for a confirmed match.");
        }
        else
        {
            verdict = MatchVerdict.Inconclusive;
            reasons.Add("Inconclusive: not enough distinctive detail visible to decide either way.");
        }

        return new ScoreOutcome(verdict, score, weights, string.Join("\n", reasons));
    }
}
