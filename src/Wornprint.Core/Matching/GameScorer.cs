using Wornprint.Core.Domain;

namespace Wornprint.Core.Matching;

/// <summary>One checked photo from a game, as input to <see cref="GameScorer"/>.</summary>
public sealed record GamePhoto(int ComparisonId, MatchVerdict Verdict, ReviewStatus Review, IReadOnlyList<ScoredFinding> Findings);

/// <summary>The combined verdict for one game.</summary>
public sealed record GameScore(
    string Game, MatchVerdict Verdict, int Score, int PhotosCombined, int PhotosSetAside,
    int DistinctiveAgreements, IReadOnlyList<int> AgreeingFeatureIds, string Explanation);

/// <summary>
/// Combines all the photos from one game into a single verdict and score, as accurately as the evidence allows.
///
/// Rather than averaging photo scores, it pools the evidence itself, detail by detail, then scores the pool with the
/// same rules as a single photo (<see cref="EvidenceScorer"/>):
///   - Different details seen in different photos add up: one photo may show the name placement and another the
///     pattern by the crest; together they prove more than either alone.
///   - The same detail seen in several photos is still one physical detail, so it counts once. Repeated sightings
///     only make it more certain: certainties combine as independent observations, 1 - (1 - c1)(1 - c2)...
///     (Low 0.4, Medium 0.7, High 1.0), so two Medium sightings (0.91) count as High and two Low (0.64) as Medium.
///   - Photos that are "Not a match", or that the examiner rejected, are set aside, not pooled. Players often change
///     shirts at half-time and a misidentified player looks like a mismatch, so mixing them in would cancel genuine
///     evidence of the shirt that was worn. They are reported with the game as a warning.
///   - Photos the examiner confirmed are pooled whatever their own verdict.
/// A game therefore reaches "Match" on the same terms as a single photo (score 75+, 3+ distinctive permanent details
/// agreeing, 2+ with high certainty, nothing unresolved), but the details may come from several photos.
/// </summary>
public static class GameScorer
{
    public static GameScore Score(string game, IReadOnlyList<GamePhoto> photos)
    {
        // The examiner has the last word; otherwise only photos that aren't a clear mismatch are pooled.
        var pooledPhotos = photos.Where(p => p.Review switch
        {
            ReviewStatus.Rejected => false,
            ReviewStatus.Confirmed => true,
            _ => p.Verdict != MatchVerdict.NotMatch,
        }).ToList();
        var setAside = photos.Count - pooledPhotos.Count;

        if (pooledPhotos.Count == 0)
        {
            var why = photos.Count == 0 ? "No photos were checked from this game."
                : $"None of the {photos.Count} photo(s) from this game match your shirt (or the examiner rejected them).";
            return new GameScore(game, photos.Count == 0 ? MatchVerdict.Inconclusive : MatchVerdict.NotMatch, 0, 0, setAside, 0, [], why);
        }

        // Pool the findings detail by detail.
        var pooled = new List<ScoredFinding>();
        foreach (var byFeature in pooledPhotos.SelectMany(p => p.Findings).GroupBy(f => f.Feature.Id))
        {
            var feature = byFeature.First().Feature;
            var agree = byFeature.Where(f => f.Result == FindingResult.Consistent).ToList();
            var disagree = byFeature.Where(f => f.Result == FindingResult.Inconsistent).ToList();
            if (agree.Count > 0)
                pooled.Add(new ScoredFinding(feature, FindingResult.Consistent, Combine(agree.Select(f => f.Certainty)), Best(agree).Observation));
            if (disagree.Count > 0)
            {
                // A clear (Medium/High) disagreement keeps its own certainty; low-certainty ones stay "unresolved".
                var clear = disagree.Where(f => f.Certainty is "High" or "Medium").ToList();
                var d = clear.Count > 0 ? Best(clear) : disagree[0];
                pooled.Add(new ScoredFinding(feature, FindingResult.Inconsistent, d.Certainty, d.Observation));
            }
            if (agree.Count == 0 && disagree.Count == 0)
                pooled.Add(new ScoredFinding(feature, FindingResult.NotVisible, "Low", ""));
        }

        var outcome = EvidenceScorer.Score(pooled, sightingConfirmed: true);
        var agreeing = pooled.Where(f => f.Result == FindingResult.Consistent && f.Feature.Distinctiveness >= 3).ToList();
        var distinctivePermanent = agreeing.Count(f => f.Feature.Permanence == Permanence.Permanent);

        var lines = new List<string>
        {
            $"Combined {pooledPhotos.Count} photo(s) from this game, detail by detail.",
            $"{agreeing.Count} distinctive detail(s) agree across them ({distinctivePermanent} permanent): " +
                (agreeing.Count > 0 ? string.Join(", ", agreeing.Select(f => $"#{f.Feature.Id}")) : "none") + ".",
            $"Combined score {outcome.Score}/100.",
        };
        // The single-photo scorer's verdict line, without its per-photo wording.
        var verdictLine = outcome.Explanation.Split('\n').LastOrDefault(l => l.StartsWith("Match") || l.StartsWith("Probable") || l.StartsWith("Inconclusive") || l.StartsWith("Not a match") || l.StartsWith("Excluded"));
        if (verdictLine is not null) lines.Add(verdictLine);
        if (setAside > 0)
            lines.Add($"{setAside} other photo(s) from this game don't match or were rejected, so they were set aside. " +
                      "That can mean a different shirt (players often change at half-time) or a different player.");

        return new GameScore(game, outcome.Verdict, outcome.Score, pooledPhotos.Count, setAside,
            agreeing.Count, agreeing.Select(f => f.Feature.Id).ToList(), string.Join("\n", lines));
    }

    /// <summary>Combines repeated sightings of one detail as independent observations.</summary>
    internal static string Combine(IEnumerable<string> certainties)
    {
        var miss = 1.0;
        foreach (var c in certainties) miss *= 1 - EvidenceScorer.CertaintyFactor(c);
        var p = 1 - miss;
        return p >= 0.85 ? "High" : p >= 0.55 ? "Medium" : "Low";
    }

    private static ScoredFinding Best(IEnumerable<ScoredFinding> fs) =>
        fs.OrderByDescending(f => EvidenceScorer.CertaintyFactor(f.Certainty)).First();
}
