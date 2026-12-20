using Veriworn.Core.Enum;
using Veriworn.Services.Imaging;

namespace Veriworn.Services.Matching;

/// <summary>
/// Applies the grading spec's game rules (section 4) to all the checked photos from one game. Fixed counts only.
///
/// Each photo is judged by <see cref="EvidenceScorer"/>. Photos the examiner rejected are left out. Each photo the
/// examiner confirmed counts separately (the examiner decides what is included); among the AI's own matches a burst of
/// near-identical shots (same moment, a second apart) is one look at the shirt, so it counts as one photo, not several.
///
/// The game is photo-matched (Full) when the examiner confirmed 3 separate photos from it and nothing contradicts
/// (the examiner's decisions win over the AI), or when:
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
    /// <param name="humanDecisions">
    /// Grade from the examiner's decisions only (how the shirt grade is set): only photos the examiner confirmed count
    /// as matches, each one separately; a mud or stain mark lines up only where the examiner set that feature to Match;
    /// a photo contradicts only where the examiner set a permanent feature to No match. What the AI reads in photos
    /// not yet reviewed is reported (<see cref="GameScore.AiSuggestedMatches"/>, <see cref="GameScore.AiContradictionsAwaiting"/>)
    /// but never changes the level. Without it, the AI's readings count too (the results page's suggestions).
    /// </param>
    public static GameScore Score(string game, IReadOnlyList<GamePhoto> photos, string? eventName = null, DateOnly? eventDate = null,
        bool patternVaries = true, bool? washed = null, bool humanDecisions = false)
    {
        var confirmed = !string.IsNullOrWhiteSpace(eventName) && eventDate is not null;
        var used = photos.Where(p => p.Review != ReviewStatus.Rejected).ToList();
        var ai = used.Select(p => (Photo: p, Outcome: EvidenceScorer.Score(p.Findings, p.SightingConfirmed, p.SleeveMismatch,
            patternVaries, washed, p.MarksMissingOnShirt))).ToList();
        var judged = ai
            // The examiner's call overrides the rules for that photo: a confirmed photo counts as a match.
            .Select(j => j.Photo.Review == ReviewStatus.Confirmed
                ? (j.Photo, Outcome: j.Outcome with { Verdict = MatchVerdict.Match, Contradicted = false })
                : humanDecisions
                    // Only confirmed photos count as matches on the grade (the examiner confirms the game on the
                    // results page). A photo not confirmed contradicts only where the examiner set a detail to No match.
                    ? (j.Photo, Outcome: j.Outcome with { Verdict = MatchVerdict.Inconclusive,
                        Contradicted = EvidenceScorer.Score(j.Photo.Findings.Where(f => f.SetByExaminer).ToList(), j.Photo.SightingConfirmed,
                            j.Photo.SleeveMismatch, patternVaries, washed, j.Photo.MarksMissingOnShirt).Contradicted })
                    : j)
            .ToList();
        var confirmedByExaminer = used.Count(p => p.Review == ReviewStatus.Confirmed);
        var unreviewed = ai.Where(j => j.Photo.Review == ReviewStatus.Unreviewed).ToList();
        var aiSuggested = humanDecisions ? unreviewed.Count(j => j.Outcome.Verdict == MatchVerdict.Match) : 0;
        var aiContradictions = humanDecisions ? unreviewed.Count(j => j.Outcome.Contradicted) : 0;

        var contradicting = judged.Where(j => j.Outcome.Contradicted).ToList();
        var matching = judged.Where(j => j.Outcome.Verdict == MatchVerdict.Match).ToList();
        // Each photo the examiner confirmed counts separately: the examiner decides what is included. Among the AI's
        // own matches, a burst of near-identical shots counts once.
        var confirmedLooks = confirmedByExaminer;
        var looks = confirmedLooks + Bursts(matching.Where(m => m.Photo.Review != ReviewStatus.Confirmed).Select(m => m.Photo).ToList()).Count;

        var matchedFindings = matching.SelectMany(m => m.Photo.Findings.Where(f => (!humanDecisions || f.ByExaminer) &&
                f.Answer == FeatureAnswer.Match && FeatureAreas.IsUnique(f.Area, patternVaries, washed)))
            .GroupBy(f => f.Feature.Id).Select(g => g.First()).ToList();
        var featureIds = matchedFindings.Select(f => f.Feature.Id).ToList();
        var nonMud = matchedFindings.Count(f => !FeatureAreas.IsMud(f.Area));
        // Match marks (10★): on the grade, only a mark the examiner confirmed lining up counts.
        var marksLineUp = washed != true && matchedFindings.Any(f => FeatureAreas.IsMud(f.Area) && (!humanDecisions || f.ByExaminer));

        GameMatchLevel level;
        if (contradicting.Count > 0) level = GameMatchLevel.Contradicted;
        // The examiner's decisions win over the AI: 3 photos the examiner confirmed are a full photo match on their own.
        else if (confirmedLooks >= FullMatchPhotos) level = GameMatchLevel.Full;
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
            GameMatchLevel.Full when confirmedLooks >= FullMatchPhotos =>
                $"Photo-matched: {confirmedLooks} separate photos confirmed as a match by the examiner, and nothing contradicts.",
            GameMatchLevel.Full => "Photo-matched: 3 separate matching photos, enough different features, and nothing contradicts.",
            GameMatchLevel.SinglePhoto when looks >= FullMatchPhotos =>
                $"Partial photo match: {looks} photos match, but the 3-photo rule also needs {FullMatchFeatures} different unique features ({FullMatchNonMudFeatures} not mud).",
            GameMatchLevel.SinglePhoto => $"Photo-matched, 1–2 photos: {looks} matching photo(s), fewer than the {FullMatchPhotos} needed for a full photo match.",
            GameMatchLevel.Contradicted => $"Contradicted: {contradicting.Count} clear photo(s) from this game do not match your shirt.",
            _ => "No photo from this game counts as a match.",
        });
        if (!confirmed) lines.Add("The game and date could not be confirmed from the photo captions.");
        if (aiSuggested > 0) lines.Add($"The AI reads {aiSuggested} more photo(s) from this game as a match; they count once the examiner confirms them.");
        if (aiContradictions > 0) lines.Add($"The AI reads {aiContradictions} photo(s) from this game as contradicting your shirt; waiting for the examiner's decision.");

        return new GameScore(game, verdict, featureIds.Count, looks, photos.Count - looks, featureIds.Count, featureIds,
            string.Join("\n", lines), level, confirmed, marksLineUp, nonMud,
            matching.Select(m => m.Photo.ComparisonId).ToList(), contradicting.Select(c => c.Photo.ComparisonId).ToList(),
            eventName, eventDate, aiSuggested, aiContradictions);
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
                if (photos[i].PictureHash is { } a && photos[j].PictureHash is { } b && ImageLoader.HashDistance(a, b) <= BurstDistance)
                    parent[Root(i)] = Root(j);
        return Enumerable.Range(0, photos.Count).GroupBy(Root).Select(g => g.Select(i => photos[i]).ToList()).ToList();
    }
}
