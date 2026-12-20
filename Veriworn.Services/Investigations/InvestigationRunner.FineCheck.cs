using System.Collections.Concurrent;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Imaging;
using Veriworn.Services.Matching;
using Veriworn.Services.Vision;

namespace Veriworn.Services.Investigations;

/// <summary>
/// Stage 4b, the side-by-side fine check. The first comparison looks at each photo on its own, at whatever size the
/// player happens to be, and on many kits the pattern meets the logo, crest and sponsor almost the same way on every
/// shirt, so shirts of the same kit can all "look the same". Here the photos still in the running are checked again:
/// each landmark area of the match shirt is cut out with the same framing as the reference, so the two are compared
/// like for like, feature by feature, at the finest level the photo allows. The answers replace the first look's for
/// those features, then the grading spec's rules run unchanged.
///
/// Then the kit control: a feature the fine check finds exactly the same on photos from two or more different games
/// can't be what singles out this shirt (each game is normally a different physical shirt), so it is set to
/// "can't see" (it no longer counts) with a note saying why.
/// </summary>
public partial class InvestigationRunner
{
    /// <summary>Starts the observation of every finding the fine check has answered.</summary>
    internal const string FineCheckMark = "Side-by-side check:";
    internal const string KitControlMark = "Not counted: kit feature.";

    /// <summary>Close-ups on both sides use this long edge, so reference and match come out at the same size.</summary>
    private const int FineCropEdge = 1000;

    private static readonly FeatureArea[] FineCheckAreas =
    [
        FeatureArea.FabricPattern, FeatureArea.CrestPlacement, FeatureArea.FrontSponsorPlacement, FeatureArea.BackSponsorPlacement,
        FeatureArea.SleeveSponsorAndPatchPlacement, FeatureArea.NameAndNumberPrint,
    ];

    private async Task FineCheckAsync(InvestigationRun run, Shirt shirt, List<ShirtFeature> features,
        IReadOnlyDictionary<CompareSide, CompareSet> sets, CancellationToken ct)
    {
        if (!Opts.FineCheck || Opts.FineCheckMaxPhotos <= 0) return;
        var byId = features.ToDictionary(f => f.Id);
        // As in the first comparison, a photo with a view picked is checked only against that side of the shirt.
        var fineSets = sets.ToDictionary(s => s.Key, s =>
        {
            var check = FineCheckFeatures(s.Value.Features, shirt.PatternVaries, Opts.FineCheckMaxFeatures);
            return new CompareSet(s.Key, check, s.Value.RefImages, null, BuildFineCheckPrefix(shirt, check, s.Value.RefImages));
        });
        CompareSet SetOf(Comparison c) => fineSets[CompareSides.Of(c.Sighting!.SourceImage!.View)];
        if (fineSets.Values.All(s => s.Features.Count == 0)) return;

        var comparisons = await db.Comparisons
            .Include(c => c.Sighting!).ThenInclude(s => s.SourceImage)
            .Include(c => c.Findings)
            .Where(c => c.Sighting!.RunId == run.Id).ToListAsync(ct);
        var shortlist = FineCheckShortlist(comparisons, byId, shirt.PatternVaries, comparisons.Count)
            .Where(c => SetOf(c).Features.Count > 0).Take(Opts.FineCheckMaxPhotos).ToList();

        if (shortlist.Count > 0)
        {
            await SetStatus(run, RunStatus.Comparing,
                $"Fine-checking {shortlist.Count} photo(s) still in the running, side by side with your shirt...", ct);
            var results = new ConcurrentDictionary<int, FineCheckResult>();

            await WarmThenParallelAsync(shortlist, ct, async (c, token) => await SetOf(c).WarmFirstAsync(async () =>
            {
                var set = SetOf(c);
                if (OverCap(run)) { run.CostCapReached = true; return; }
                using var trace = AiTraceScope.Begin(new(SourceImageId: c.Sighting!.SourceImageId, SightingId: c.SightingId, ComparisonId: c.Id));
                long tin = 0, tout = 0;
                decimal tcost = 0;
                try
                {
                    var sighting = c.Sighting!;
                    var matchFile = sighting.SourceImage!.FileId!.Value;
                    var (parts, lin, lout, lcost) = await FineCheckPartsAsync(set.Prefix, sighting, token);
                    tin += lin; tout += lout; tcost += lcost;
                    var zoomable = set.RefImages.ToDictionary(r => r.Name, r => r.Image.FileId);
                    zoomable["match"] = matchFile;
                    var r = await GatedAsync(() => vision.RequestAsync<FineCheckResult>("finecheck", Prompts.FineCheck, parts, Schemas.FineCheck,
                        Opts.FineCheckEffort, zoomable, Opts.FineCheckMaxZooms, token), token);
                    tin += r.InputTokens; tout += r.OutputTokens; tcost += r.CostUsd;
                    results[c.Id] = r.Value;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.LogWarning(ex, "Fine check failed for comparison {Id}", c.Id);
                }
                await WithDb(async () =>
                {
                    run.InputTokens += tin; run.OutputTokens += tout; run.CostUsd += tcost;
                    await db.SaveChangesAsync(CancellationToken.None);
                });
            }, token));

            await WithDb(async () =>
            {
                foreach (var c in shortlist)
                    if (results.TryGetValue(c.Id, out var r)) ApplyFineCheck(c, r, byId);
                await db.SaveChangesAsync(CancellationToken.None);
            });
        }

        // The kit control runs over every fine-checked photo of the run, including any carried over from an earlier run.
        await WithDb(async () =>
        {
            var changed = ApplyKitControl(comparisons);
            foreach (var c in changed.Concat(shortlist).Distinct()) Rescore(c, byId, shirt.PatternVaries);
            await db.SaveChangesAsync(CancellationToken.None);
        });
    }

    /// <summary>
    /// The features worth a fine check: placement and pattern features that can count as unique, pattern first.
    /// Mud and damage come and go, and the kit's standard design is the same on every shirt, so neither is checked here.
    /// </summary>
    /// <summary>Whether the fine check has rewritten any of this comparison's findings.</summary>
    internal static bool WasFineChecked(Comparison c) => c.Findings.Any(f => f.Observation.Contains(FineCheckMark));

    internal static List<ShirtFeature> FineCheckFeatures(IEnumerable<ShirtFeature> features, bool patternVaries, int max) =>
        features
            .Where(f => FineCheckAreas.Contains(FeatureAreas.Of(f)) && FeatureAreas.IsUnique(FeatureAreas.Of(f), patternVaries))
            .OrderBy(f => FeatureAreas.Of(f) == FeatureArea.FabricPattern ? 0 : 1)
            .ThenBy(f => f.Permanence == Permanence.Permanent ? 0 : 1)
            .ThenByDescending(f => f.Distinctiveness).ThenBy(f => f.Id)
            .Take(Math.Max(0, max))
            .ToList();

    /// <summary>
    /// The photos to fine-check: still in the running (not ruled out, the right player and sleeve, not rejected by the
    /// examiner, not checked already), best-placed games first, then matching photos, then the most features agreeing
    /// at any certainty. Capped by photos rather than games, so a game the first look ranked low can still be checked.
    /// </summary>
    internal static List<Comparison> FineCheckShortlist(IReadOnlyList<Comparison> comparisons, IReadOnlyDictionary<int, ShirtFeature> features,
        bool patternVaries, int max)
    {
        var games = ScoreGames(comparisons, features, patternVaries).ToDictionary(g => g.Game);
        static int Rank(GameMatchLevel l) => l switch
        {
            GameMatchLevel.Full => 0,
            GameMatchLevel.SinglePhoto => 1,
            GameMatchLevel.None => 2,
            _ => 3,
        };
        return comparisons
            .Where(c => c.SightingConfirmed && c.Review != ReviewStatus.Rejected && c.Verdict != MatchVerdict.NotMatch
                && !EvidenceScorer.SleeveLengthMismatch(c.ReferenceSleeveLength, c.ObservedSleeveLength)
                && !c.Findings.Any(f => f.Observation.Contains(FineCheckMark)))
            .Select(c => (C: c, Game: games[EventLabel(c.Sighting!.SourceImage!)]))
            .Where(x => x.Game.Level != GameMatchLevel.Contradicted)
            .OrderBy(x => Rank(x.Game.Level))
            .ThenByDescending(x => x.C.Verdict == MatchVerdict.Match)
            .ThenByDescending(x => x.C.Findings.Count(f => f.Result == FindingResult.Consistent))
            .ThenBy(x => x.C.Id)
            .Take(Math.Max(0, max))
            .Select(x => x.C)
            .ToList();
    }

    /// <summary>
    /// Everything that is the same for every photo: the features to check, the reference shirt's landmark areas and a
    /// close-up of each feature. Cached after the first photo.
    /// </summary>
    private List<VisionPart> BuildFineCheckPrefix(Shirt shirt, List<ShirtFeature> check, List<(string Name, ShirtImage Image)> refImages)
    {
        var sb = new StringBuilder(FingerprintService.DescribeShirt(shirt));
        sb.AppendLine().AppendLine().AppendLine("FEATURES TO CHECK (answer every number):");
        foreach (var f in check)
            sb.AppendLine($"#{f.Id} [{FeatureAreas.Label(FeatureAreas.Of(f))}] Where: {f.Region}. What: {f.Description}");
        var prefix = new List<VisionPart> { VisionPart.FromText(sb.ToString()) };

        var refs = refImages.ToDictionary(r => r.Image.Id, r => r.Image);
        if (LandmarkSet.Parse(shirt.LandmarksJson) is { ImageId: { } lmId } lm && refs.TryGetValue(lmId, out var lmImage))
        {
            foreach (var (key, label, region) in lm.Regions())
            {
                prefix.Add(VisionPart.FromText($"REFERENCE, {label} [{key}] - natural colour:"));
                prefix.Add(VisionPart.FromCrop(lmImage.FileId, region, minLongEdge: FineCropEdge));
                prefix.Add(VisionPart.FromText($"REFERENCE, {label} [{key}] - pattern-enhanced:"));
                prefix.Add(VisionPart.FromCrop(lmImage.FileId, region, enhanced: true, minLongEdge: FineCropEdge));
            }
        }
        foreach (var f in check)
        {
            if (Boxes.Parse(f.RefBox) is not { } box || f.RefImageId is not { } imgId || !refs.TryGetValue(imgId, out var img)) continue;
            var enhanced = FeatureAreas.Of(f) == FeatureArea.FabricPattern;
            prefix.Add(VisionPart.FromText($"REFERENCE close-up of feature #{f.Id} ({(enhanced ? "pattern-enhanced" : "natural colour")}):"));
            prefix.Add(VisionPart.FromCrop(img.FileId, ShirtAlignment.Grow(box), enhanced: enhanced, minLongEdge: Opts.AlignedCropEdge));
        }
        prefix[^1] = prefix[^1] with { CacheAfter = true };
        return prefix;
    }

    /// <summary>
    /// The match side: the whole photo, a close-up of the player's shirt, and the same landmark areas as the reference,
    /// framed the same way. Landmarks the scan didn't record (economy scans don't) are found first with a cheap call.
    /// </summary>
    private async Task<(List<VisionPart> Parts, long In, long Out, decimal Cost)> FineCheckPartsAsync(
        List<VisionPart> prefix, Sighting sighting, CancellationToken ct)
    {
        var matchFile = sighting.SourceImage!.FileId!.Value;
        var shirtBox = Boxes.Parse(sighting.ShirtBox);
        var closeUp = shirtBox is null ? null : Expand(shirtBox, 60);
        long tin = 0, tout = 0;
        decimal cost = 0;

        var lm = LandmarkSet.Parse(sighting.LandmarksJson);
        if (lm is null)
        {
            int[] area = closeUp ?? [0, 0, 1000, 1000];
            try
            {
                var r = await GatedAsync(() => vision.RequestAsync<LocateResult>("locate", Prompts.Locate,
                    [VisionPart.FromCrop(matchFile, area), VisionPart.FromText($"The player to look at: {sighting.PositionInFrame}.")],
                    Schemas.Locate, "low", null, 0, ct, Opts.FineCheckLocateModel), ct);
                tin = r.InputTokens; tout = r.OutputTokens; cost = r.CostUsd;
                lm = LocatedLandmarks(r.Value, area, shirtBox);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "Locating the landmarks failed for sighting {Id}", sighting.Id);
            }
        }

        var parts = new List<VisionPart>(prefix)
        {
            VisionPart.FromText("MATCH PHOTOGRAPH (zoom name \"match\"):"),
            VisionPart.FromImage(matchFile, maxLongEdge: Opts.CompareMatchImageEdge),
        };
        if (closeUp is not null)
        {
            parts.Add(VisionPart.FromText($"CLOSE-UP of the player's shirt at full resolution (match box [{string.Join(", ", closeUp)}]):"));
            parts.Add(VisionPart.FromCrop(matchFile, closeUp));
        }
        var regions = lm?.Regions() ?? [];
        if (regions.Count > 0)
        {
            parts.Add(VisionPart.FromText("MATCH SHIRT, the same areas framed the same way as the reference close-ups, so each printed element " +
                "is about the same size in both. Lay each one over its reference counterpart:"));
            foreach (var (key, label, region) in regions)
            {
                parts.Add(VisionPart.FromText($"MATCH, {label} [{key}] (match box [{string.Join(", ", region)}]) - natural colour:"));
                parts.Add(VisionPart.FromCrop(matchFile, region, minLongEdge: FineCropEdge));
                parts.Add(VisionPart.FromText($"MATCH, {label} [{key}] - pattern-enhanced:"));
                parts.Add(VisionPart.FromCrop(matchFile, region, enhanced: true, minLongEdge: FineCropEdge));
            }
        }
        else
        {
            parts.Add(VisionPart.FromText("The logo, crest and sponsor could not be located automatically on this match shirt: use the zoom " +
                "tool on \"match\" to find each one and frame it as in the reference close-ups."));
        }
        parts.Add(VisionPart.FromText($"Check the player at: {sighting.PositionInFrame}. Seen from: {SeenFrom(sighting)}.\n{ImageMetaText(sighting.SourceImage)}"));
        return (parts, tin, tout, cost);
    }

    /// <summary>
    /// The landmarks the locate call found on a close-up, as boxes on the whole photo. The pixel check runs on the
    /// close-up's own boxes, before they are mapped: once mapped every box is in range, so a pixel answer would get
    /// through and the in-range ones (pixels too) would be placed wrongly.
    /// </summary>
    internal static LandmarkSet? LocatedLandmarks(LocateResult r, int[] area, IReadOnlyList<int>? shirtBox)
    {
        if (Boxes.LooksLikePixels([r.LogoBox, r.CrestBox, r.SponsorBox])) return null;
        return LandmarkSet.From(null, ToPhotoBox(r.LogoBox, area), ToPhotoBox(r.CrestBox, area), ToPhotoBox(r.SponsorBox, area), shirtBox);
    }

    /// <summary>
    /// A box in thousandths of a close-up, as thousandths of the whole photo. Both edges are rounded (truncating
    /// pulled the box up and to the left). Null when empty or out of range.
    /// </summary>
    internal static List<int>? ToPhotoBox(IReadOnlyList<int>? box, int[] area) => Boxes.ToPhoto(box, area);

    /// <summary>The fine check's answers replace the first look's for the features it checked; the first look is kept in the note.</summary>
    internal static void ApplyFineCheck(Comparison c, FineCheckResult r, IReadOnlyDictionary<int, ShirtFeature> features)
    {
        foreach (var x in r.Findings)
        {
            if (!features.ContainsKey(x.FeatureNumber)) continue;
            var f = c.Findings.FirstOrDefault(f => f.ShirtFeatureId == x.FeatureNumber);
            if (f is null || f.Rejected) continue;
            var before = $"{f.Result} ({f.Certainty})";
            (f.Result, f.Certainty) = x.Result switch
            {
                "Same" => (FindingResult.Consistent, x.Certainty),
                "Different" => (FindingResult.Inconsistent, x.Certainty),
                _ => (FindingResult.NotVisible, "Low"),
            };
            var verdict = x.Result switch { "Same" => "the same on both shirts", "Different" => "different", _ => "can't be resolved on the match shirt" };
            f.Observation = $"{FineCheckMark} {verdict}. Reference: {x.ReferencePoint} Match: {x.MatchPoint} (First look: {before}: {f.Observation})";
        }
        if (!string.IsNullOrWhiteSpace(r.Summary))
            c.Assessment = $"{c.Assessment}\n\nSide-by-side fine check: {r.Summary}".Trim();
    }

    /// <summary>
    /// A feature the fine check found exactly the same on photos from two or more different games is part of the kit's
    /// design, not of this shirt: those findings stop counting (set to Low, which reads as "can't see"). If the same
    /// shirt really was worn in both games, the note says so and the examiner can restore it. Returns the comparisons changed.
    /// </summary>
    internal static List<Comparison> ApplyKitControl(IReadOnlyList<Comparison> comparisons)
    {
        var changed = new List<Comparison>();
        var matching = comparisons
            .SelectMany(c => c.Findings
                .Where(f => f.ShirtFeatureId is not null && !f.Rejected && f.ExaminerAnswer is null && f.Observation.Contains(FineCheckMark)
                    && FeatureAreas.Answer(f.Result, f.Certainty) == FeatureAnswer.Match)
                .Select(f => (Game: EventLabel(c.Sighting!.SourceImage!), Comparison: c, Finding: f)))
            .GroupBy(x => x.Finding.ShirtFeatureId!.Value);
        foreach (var feature in matching)
        {
            var games = feature.Select(x => x.Game).Distinct().OrderBy(g => g).ToList();
            if (games.Count < 2) continue;
            foreach (var x in feature)
            {
                x.Finding.Certainty = "Low";
                x.Finding.Observation = $"{KitControlMark} The side-by-side check found this exactly the same on photos from " +
                    $"{games.Count} different games ({string.Join(", ", games)}), so on this kit it doesn't single out one shirt. " +
                    $"If the same shirt was worn in those games, an examiner can restore it. {x.Finding.Observation}";
                changed.Add(x.Comparison);
            }
        }
        return changed.Distinct().ToList();
    }
}
