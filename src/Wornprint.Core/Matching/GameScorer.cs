using Wornprint.Core.Domain;

namespace Wornprint.Core.Matching;

/// <summary>One checked photo from a game, as input to <see cref="GameScorer"/>.</summary>
/// <param name="PictureHash">The photo's picture fingerprint (see ImageLoader.PictureHash), to spot burst shots.</param>
/// <param name="MarksMissingOnShirt">Marks (mud, stains, blood) seen in the photo that the shirt doesn't have.</param>
public sealed record GamePhoto(int ComparisonId, ReviewStatus Review, IReadOnlyList<ScoredFinding> Findings, long? PictureHash = null,
    bool SightingConfirmed = true, bool SleeveMismatch = false, int MarksMissingOnShirt = 0);

/// <summary>How far one game gets under the photo-match rules (spec section 4).</summary>
public enum GameMatchLevel
{
    /// <summary>No photo from the game counts as a match.</summary>
    None,
    /// <summary>1 or 2 photos count as a match (or 3+ without enough different features): grade 9 territory.</summary>
    SinglePhoto,
    /// <summary>3 separate matching photos, 4+ different unique features (2+ not mud), nothing contradicts: grade 10 / 10★.</summary>
    Full,
    /// <summary>A clear photo from this game contradicts the shirt.</summary>
    Contradicted,
}

/// <summary>The result for one game.</summary>
/// <param name="Score">Not a score out of 100: the number of different unique features that match across the matching photos.</param>
/// <param name="PhotosCombined">Matching photos, counting a burst of near-identical shots once.</param>
/// <param name="PhotosSetAside">Photos not used: not this player or shirt, rejected by the examiner, or not enough to match.</param>
/// <param name="DistinctiveAgreements">Different unique features matching (same as Score).</param>
/// <param name="Confirmed">
/// The game and date are known from the photo captions. The spec also wants them checked against the fixture list;
/// that check is not built yet, so for now the caption metadata (event name and date) is taken as confirmation.
/// </param>
/// <param name="MarksLineUp">On an unwashed shirt, a mud or stain mark lines up in at least one matching photo (needed for 10★).</param>
public sealed record GameScore(
    string Game, MatchVerdict Verdict, int Score, int PhotosCombined, int PhotosSetAside,
    int DistinctiveAgreements, IReadOnlyList<int> AgreeingFeatureIds, string Explanation,
    GameMatchLevel Level = GameMatchLevel.None, bool Confirmed = false, bool MarksLineUp = false,
    int NonMudAgreements = 0, IReadOnlyList<int>? MatchingComparisonIds = null, IReadOnlyList<int>? ContradictingComparisonIds = null,
    string? EventName = null, DateOnly? EventDate = null);

/// <summary>
/// Applies the grading spec's game rules (section 4) to all the checked photos from one game. Fixed counts only.
///
/// Each photo is judged by <see cref="EvidenceScorer"/>. Photos the examiner rejected are left out. A burst of
/// near-identical shots (same moment, a second apart) is one look at the shirt, so it counts as one photo, not several.
///
/// The game is photo-matched (Full) when:
///   - 3 separate photos each count as a match,
///   - across them at least 4 different unique features match, at least 2 of them not mud or stains,
///   - no clear photo from the game contradicts the shirt.
/// Single photo (SinglePhoto): 1 or 2 matching photos (or 3+ that don't reach the feature counts), nothing contradicting.
/// Contradicted: any clear photo from the game rules the shirt out. One clear contradiction is enough.
/// Whether the game and date are confirmed is reported separately: an unconfirmed game goes to human review.
/// </summary>
public static class GameScorer
{
    public const int FullMatchPhotos = 3;
    public const int FullMatchFeatures = 4;
    public const int FullMatchNonMudFeatures = 2;

    /// <param name="eventName">The game as the captions give it ("Home v Away"); with <paramref name="eventDate"/> it confirms the game.</param>
    public static GameScore Score(string game, IReadOnlyList<GamePhoto> photos, string? eventName = null, DateOnly? eventDate = null,
        bool patternVaries = true, bool? washed = null)
    {
        var confirmed = !string.IsNullOrWhiteSpace(eventName) && eventDate is not null;
        var used = photos.Where(p => p.Review != ReviewStatus.Rejected).ToList();
        var judged = used.Select(p => (Photo: p, Outcome: EvidenceScorer.Score(p.Findings, p.SightingConfirmed, p.SleeveMismatch,
            patternVaries, washed, p.MarksMissingOnShirt)))
            // The examiner's call overrides the rules for that photo: a confirmed photo counts as a match.
            .Select(j => j.Photo.Review == ReviewStatus.Confirmed
                ? (j.Photo, Outcome: j.Outcome with { Verdict = MatchVerdict.Match, Contradicted = false })
                : j)
            .ToList();
        var confirmedByExaminer = used.Count(p => p.Review == ReviewStatus.Confirmed);

        var contradicting = judged.Where(j => j.Outcome.Contradicted).ToList();
        var matching = judged.Where(j => j.Outcome.Verdict == MatchVerdict.Match).ToList();
        var looks = Bursts(matching.Select(m => m.Photo).ToList()).Count;

        var matchedFindings = matching.SelectMany(m => m.Photo.Findings.Where(f =>
                f.Answer == FeatureAnswer.Match && FeatureAreas.IsUnique(f.Area, patternVaries, washed)))
            .GroupBy(f => f.Feature.Id).Select(g => g.First()).ToList();
        var featureIds = matchedFindings.Select(f => f.Feature.Id).ToList();
        var nonMud = matchedFindings.Count(f => !FeatureAreas.IsMud(f.Area));
        var marksLineUp = washed != true && matchedFindings.Any(f => FeatureAreas.IsMud(f.Area));

        GameMatchLevel level;
        if (contradicting.Count > 0) level = GameMatchLevel.Contradicted;
        else if (looks >= FullMatchPhotos && featureIds.Count >= FullMatchFeatures && nonMud >= FullMatchNonMudFeatures) level = GameMatchLevel.Full;
        else if (looks >= 1) level = GameMatchLevel.SinglePhoto;
        else level = GameMatchLevel.None;

        var verdict = level switch
        {
            GameMatchLevel.Full => MatchVerdict.Match,
            GameMatchLevel.SinglePhoto => MatchVerdict.ProbableMatch,
            GameMatchLevel.Contradicted => MatchVerdict.NotMatch,
            _ => photos.Count == 0 ? MatchVerdict.Inconclusive
                : judged.All(j => j.Outcome.Verdict == MatchVerdict.NotMatch) ? MatchVerdict.NotMatch : MatchVerdict.Inconclusive,
        };

        var lines = new List<string>
        {
            $"{photos.Count} photo(s) checked from this game; {matching.Count} count as a match" +
                (looks < matching.Count ? $" ({looks} separate, after counting near-identical burst shots once)." : "."),
            $"{featureIds.Count} different unique feature(s) match across them ({nonMud} not mud or stains).",
        };
        if (photos.Count - used.Count > 0) lines.Add($"{photos.Count - used.Count} photo(s) rejected by the examiner and left out.");
        if (confirmedByExaminer > 0) lines.Add($"{confirmedByExaminer} photo(s) confirmed as a match by the examiner, overriding the rules for those photos.");
        lines.Add(level switch
        {
            GameMatchLevel.Full => "Photo-matched: 3 separate matching photos, enough different features, and nothing contradicts.",
            GameMatchLevel.SinglePhoto when looks >= FullMatchPhotos =>
                $"Single photo match: {looks} photos match, but the 3-photo rule also needs {FullMatchFeatures} different unique features ({FullMatchNonMudFeatures} not mud).",
            GameMatchLevel.SinglePhoto => $"Single photo match: {looks} matching photo(s), fewer than the {FullMatchPhotos} needed for a full photo match.",
            GameMatchLevel.Contradicted => $"Contradicted: {contradicting.Count} clear photo(s) from this game do not match your shirt.",
            _ => "No photo from this game counts as a match.",
        });
        if (!confirmed) lines.Add("The game and date could not be confirmed from the photo captions.");

        return new GameScore(game, verdict, featureIds.Count, looks, photos.Count - looks, featureIds.Count, featureIds,
            string.Join("\n", lines), level, confirmed, marksLineUp, nonMud,
            matching.Select(m => m.Photo.ComparisonId).ToList(), contradicting.Select(c => c.Photo.ComparisonId).ToList(),
            eventName, eventDate);
    }

    /// <summary>Picture hashes this close (bits out of 64) are the same moment: a burst, or the same photo re-saved.</summary>
    public const int BurstDistance = 6;

    /// <summary>Groups the photos into bursts of near-identical shots (photos without a hash stand alone).</summary>
    internal static List<List<GamePhoto>> Bursts(IReadOnlyList<GamePhoto> photos)
    {
        var parent = Enumerable.Range(0, photos.Count).ToArray();
        int Root(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
        for (var i = 0; i < photos.Count; i++)
            for (var j = i + 1; j < photos.Count; j++)
                if (photos[i].PictureHash is { } a && photos[j].PictureHash is { } b && Vision.ImageLoader.HashDistance(a, b) <= BurstDistance)
                    parent[Root(i)] = Root(j);
        return Enumerable.Range(0, photos.Count).GroupBy(Root).Select(g => g.Select(i => photos[i]).ToList()).ToList();
    }
}
