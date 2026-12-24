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
///   - across them at least 4 different unique features match, at least 2 of them not mud or stains (all alignment
///     details together count as one at most, see <see cref="FeatureAreas.CountUnique"/>),
///   - the photos that don't fit are another shirt's (below), or there are none.
/// Single photo (SinglePhoto): 1 or 2 matching photos (or 3+ that don't reach the feature counts), nothing contradicting.
/// Another shirt: a player can wear more than one shirt in a game, so once the game has a matching photo, the clear
/// photos that don't fit are taken to show another shirt. They are left out, never held against this one, and reported
/// (<see cref="GameScore.OtherShirtComparisonIds"/>). On the grade that takes a photo the examiner confirmed.
/// Contradicted: no photo matches, and a clear photo from the game rules the shirt out. On the results page one is
/// enough. On the grade it takes <see cref="ContradictingPhotos"/>, and no photo the AI reads as a match may still be
/// waiting for the examiner: a player wears several shirts a game, so one photo never rules the whole game out.
/// Whether the game is named is reported separately: a game with no name goes to human review. The match date plays no
/// part in the matching.
/// </summary>
public static class GameScorer
{
    public const int FullMatchPhotos = 3;
    public const int FullMatchFeatures = 4;
    public const int FullMatchNonMudFeatures = 2;

    /// <summary>On the grade, how many photos must not fit (with none matching) before the game contradicts the shirt.</summary>
    public const int ContradictingPhotos = 2;

    /// <param name="eventName">The game as the photos' details give it ("Home v Away").</param>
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
        var confirmed = !string.IsNullOrWhiteSpace(eventName);
        var used = photos.Where(p => p.Review != ReviewStatus.Rejected).ToList();
        var ai = used.Select(p => (Photo: p, Outcome: EvidenceScorer.Score(p.Findings, p.SightingConfirmed, p.SleeveMismatch,
            patternVaries, washed, p.MarksMissingOnShirt, p.PoppyMismatch))).ToList();
        var judged = ai
            // The examiner's call overrides the rules for that photo: a confirmed photo counts as a match.
            .Select(j => j.Photo.Review == ReviewStatus.Confirmed
                ? (j.Photo, Outcome: j.Outcome with { Verdict = MatchVerdict.Match, Contradicted = false })
                : humanDecisions
                    // Only confirmed photos count as matches on the grade (the examiner confirms the game on the
                    // results page). A photo not confirmed contradicts only where the examiner set a detail to No match.
                    ? (j.Photo, Outcome: j.Outcome with { Verdict = MatchVerdict.Inconclusive,
                        Contradicted = EvidenceScorer.Score(j.Photo.Findings.Where(f => f.SetByExaminer).ToList(), j.Photo.SightingConfirmed,
                            j.Photo.SleeveMismatch, patternVaries, washed, j.Photo.MarksMissingOnShirt, j.Photo.PoppyMismatch).Contradicted })
                    : j)
            .ToList();
        var confirmedByExaminer = used.Count(p => p.Review == ReviewStatus.Confirmed);
        var unreviewed = ai.Where(j => j.Photo.Review == ReviewStatus.Unreviewed).ToList();
        var aiSuggested = humanDecisions ? unreviewed.Count(j => j.Outcome.Verdict == MatchVerdict.Match) : 0;
        var aiContradicting = humanDecisions ? unreviewed.Where(j => j.Outcome.Contradicted).Select(j => j.Photo.ComparisonId).ToList() : [];

        var matching = judged.Where(j => j.Outcome.Verdict == MatchVerdict.Match).ToList();
        var contradicting = judged.Where(j => j.Outcome.Contradicted).Select(j => j.Photo.ComparisonId).ToList();
        // The game has a match, so the photos that don't fit show another shirt the player wore (graded from the
        // examiner's decisions, only photos the examiner confirmed are in "matching").
        List<int> otherShirt = [];
        if (matching.Count > 0)
        {
            otherShirt = [.. contradicting.Union(aiContradicting)];
            contradicting = [];
            aiContradicting = [];
        }
        var aiContradictions = aiContradicting.Count;
        // Each photo the examiner confirmed counts separately: the examiner decides what is included. Among the AI's
        // own matches, a burst of near-identical shots counts once.
        var confirmedLooks = confirmedByExaminer;
        var looks = confirmedLooks + Bursts(matching.Where(m => m.Photo.Review != ReviewStatus.Confirmed).Select(m => m.Photo).ToList()).Count;

        var matchedFindings = matching.SelectMany(m => m.Photo.Findings.Where(f => (!humanDecisions || f.ByExaminer) &&
                f.Answer == FeatureAnswer.Match && FeatureAreas.IsUnique(f.Area, patternVaries, washed)))
            .GroupBy(f => f.Feature.Id).Select(g => g.First())
            // The strongest evidence is named first.
            .OrderBy(f => FeatureAreas.IsAlignment(f.Feature, patternVaries)).ToList();
        var featureIds = matchedFindings.Select(f => f.Feature.Id).ToList();
        var features = FeatureAreas.CountUnique(matchedFindings.Select(f => f.Feature), patternVaries);
        var nonMud = FeatureAreas.CountUnique(matchedFindings.Where(f => !FeatureAreas.IsMud(f.Area)).Select(f => f.Feature), patternVaries);
        // Match marks: on the grade, only a mark the examiner confirmed lining up counts.
        var marksLineUp = washed != true && matchedFindings.Any(f => FeatureAreas.IsMud(f.Area) && (!humanDecisions || f.ByExaminer));

        GameMatchLevel level;
        var contradicted = humanDecisions ? contradicting.Count >= ContradictingPhotos && aiSuggested == 0 : contradicting.Count > 0;
        if (contradicted) level = GameMatchLevel.Contradicted;
        // The examiner's decisions win over the AI: 3 photos the examiner confirmed are a full photo match on their own.
        else if (confirmedLooks >= FullMatchPhotos) level = GameMatchLevel.Full;
        else if (looks >= FullMatchPhotos && features >= FullMatchFeatures && nonMud >= FullMatchNonMudFeatures) level = GameMatchLevel.Full;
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
            $"We checked {PlainEnglish.Count(photos.Count, "photo")} from this game, and {matching.Count} {(matching.Count == 1 ? "counts" : "count")} as a match" +
                (looks < matching.Count ? $" ({looks} separate, after counting near-identical burst shots once)." : "."),
            $"{PlainEnglish.Count(features, "different unique feature")} {(features == 1 ? "matches" : "match")} across them ({nonMud} not mud or stains). Details of where badges and prints sit count as one at most.",
        };
        if (photos.Count - used.Count > 0) lines.Add($"{PlainEnglish.Count(photos.Count - used.Count, "photo")} rejected by the examiner and left out.");
        if (confirmedByExaminer > 0) lines.Add($"{PlainEnglish.Count(confirmedByExaminer, "photo")} confirmed as a match by the examiner, overriding the rules for those photos.");
        lines.Add(level switch
        {
            GameMatchLevel.Full when confirmedLooks >= FullMatchPhotos =>
                $"Photo-matched: {confirmedLooks} separate photos confirmed as a match by the examiner.",
            GameMatchLevel.Full => "Photo-matched: 3 separate matching photos, and enough different features.",
            GameMatchLevel.SinglePhoto when looks >= FullMatchPhotos =>
                $"Partial photo match: {looks} photos match, but the 3-photo rule also needs {FullMatchFeatures} different unique features ({FullMatchNonMudFeatures} not mud).",
            GameMatchLevel.SinglePhoto => $"Photo-matched, 1–2 photos: {PlainEnglish.Count(looks, "matching photo")}, fewer than the {FullMatchPhotos} needed for a full photo match.",
            GameMatchLevel.Contradicted => $"Contradicted: {PlainEnglish.Count(contradicting.Count, "clear photo")} from this game {(contradicting.Count == 1 ? "doesn't" : "don't")} match your shirt.",
            _ => "No photo from this game counts as a match.",
        });
        if (otherShirt.Count > 0) lines.Add($"{PlainEnglish.Count(otherShirt.Count, "photo")} from this game {(otherShirt.Count == 1 ? "looks like a different shirt, so it was" : "look like a different shirt, so they were")} left out.");
        if (contradicting.Count > 0 && !contradicted)
            lines.Add($"{PlainEnglish.Count(contradicting.Count, "photo")} from this game {(contradicting.Count == 1 ? "doesn't" : "don't")} fit your shirt. The player may have worn more than one, so this doesn't rule the game out.");
        if (!confirmed) lines.Add("The photos' details don't name the game.");
        if (aiSuggested > 0) lines.Add($"The AI reads {PlainEnglish.Count(aiSuggested, "more photo")} from this game as a match, which will count once the examiner confirms.");
        if (aiContradictions > 0) lines.Add($"The AI reads {PlainEnglish.Count(aiContradictions, "photo")} from this game as not matching your shirt; waiting for the examiner's decision.");

        return new GameScore(game, verdict, features, looks, photos.Count - looks, features, featureIds,
            string.Join("\n", lines), level, confirmed, marksLineUp, nonMud,
            matching.Select(m => m.Photo.ComparisonId).ToList(), contradicting,
            eventName, eventDate, aiSuggested, aiContradictions, otherShirt);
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
