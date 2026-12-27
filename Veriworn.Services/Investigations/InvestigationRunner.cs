using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Imaging;
using Veriworn.Services.Matching;
using Veriworn.Services.Vision;
using Veriworn.Services.Interfaces;

namespace Veriworn.Services.Investigations;

/// <summary>
/// Runs one investigation end to end:
///   1. fingerprint the shirt (if not already done),
///   2. re-index the library,
///   3. scan every photo for players wearing the target kit/number (cheap, low effort),
///   4. compare each candidate in detail against the fingerprint (reference photos are prompt-cached),
///   5. score each comparison with <see cref="EvidenceScorer"/> and write the report.
/// </summary>
public partial class InvestigationRunner(
    VeriwornDbContext db,
    IFingerprintService fingerprints,
    ILibraryIndexer indexer,
    IClaudeKeys keys,
    ImageLoader imageLoader,
    IOptions<ClaudeOptions> options,
    ILogger<InvestigationRunner> log) : IInvestigationRunner
{
    private readonly SemaphoreSlim _dbLock = new(1, 1);
    private readonly SemaphoreSlim _apiGate = new(Math.Max(1, options.Value.MaxParallelRequests));
    private ClaudeOptions Opts => options.Value;
    // Sends the run's AI requests with its company's own API key (set at the start of RunAsync / RewriteReportAsync).
    private IClaudeVisionClient vision = null!;

    public async Task RunAsync(int runId, CancellationToken ct)
    {
        var run = await db.Runs.Include(r => r.Shirt).Include(r => r.Library)
            .FirstOrDefaultAsync(r => r.Id == runId, ct) ?? throw new KeyNotFoundException($"Run {runId} not found.");
        run.StartedUtc ??= DateTime.UtcNow;   // kept when a run interrupted by a restart is resumed
        run.Error = null;
        // Every AI request made for this run is logged against it (stages below add the photo, sighting, comparison).
        using var trace = AiTraceScope.Begin(new(CompanyId: run.CompanyId, ShirtId: run.ShirtId, RunId: run.Id));

        try
        {
            // The main model chosen when the run was started (fingerprint, compare, report); the cheap economy
            // scan and pre-screen keep their own models.
            var model = run.Model ?? Opts.Model;
            vision = (await keys.VisionForCompanyAsync(run.CompanyId, ct)).WithModel(model);

            // 1. Fingerprint
            if (run.Shirt!.FingerprintStatus != FingerprintStatus.Ready)
            {
                await SetStatus(run, RunStatus.Fingerprinting, "Studying the reference photos of the shirt...", ct);
                var (i, o) = await fingerprints.BuildAsync(run.ShirtId, ct, model);
                run.InputTokens += i; run.OutputTokens += o;
            }

            var shirt = await db.Shirts.Include(s => s.Images).Include(s => s.Features)
                .AsNoTracking().FirstAsync(s => s.Id == run.ShirtId, ct);
            var features = shirt.Features.Where(f => !f.Disabled && !f.Archived).OrderBy(f => f.Id).ToList();
            if (features.Count == 0)
                throw new InvalidOperationException("The shirt has no fingerprint features to compare.");

            // The keys capture everything each stage's answer depends on; matching keys let us reuse earlier results.
            var scanPrefix = BuildScanPrefix(shirt);
            // Feature alignment needs the logo, crest and sponsor on the match shirt. Economy scans don't keep them, so economy
            // runs find them with a small request just before each comparison (LocateLandmarksAsync).
            var alignPlan = Opts.AlignedCloseUps ? PlanAlignment(shirt, features, Opts.AlignedMaxFeatures, imageLoader.AspectOf) : null;
            // A photo is compared only with the side of the shirt it shows. The key covers the whole shirt; the
            // side each earlier comparison was made against is checked photo by photo (ReuseEarlierScansAsync).
            var compareSets = CompareSides.Every
                .ToDictionary(side => side, side => BuildCompareSet(shirt, features, side, alignPlan, Opts.AlignedCropEdge));
            var comparePrefix = compareSets[CompareSide.All].Prefix;
            // Economy runs scan with a different model, so their scans are kept apart from full-price ones.
            run.ScanKey = run.Economy
                ? Key("scan", "economy-no-landmarks", Opts.EconomyScanModel, Opts.EconomyScanEffort, Prompts.Scan, Schemas.Scan, Describe(scanPrefix), Edge(Opts.ScanImageEdge))
                : Key("scan", model, Opts.ScanEffort, Prompts.Scan, Schemas.Scan, Describe(scanPrefix), Edge(Opts.ScanImageEdge));
            // The writing style (Prompts.CompareInPlainEnglish) is left out on purpose: it changes no answer, so earlier
            // comparisons stay reusable for free.
            run.CompareKey = Key("compare", model, Opts.CompareEffort, Prompts.Compare, Schemas.Compare, Describe(comparePrefix), Edge(Opts.CompareMatchImageEdge),
                alignPlan is null ? "" : $"aligned edge {Opts.AlignedCropEdge} zooms {Opts.CompareMaxZoomsAligned}",
                Opts.FineCheck ? $"finecheck {Opts.FineCheckMaxPhotos} {Opts.FineCheckMaxFeatures} {Opts.FineCheckEffort}" : "");

            // 2. Index
            await SetStatus(run, RunStatus.Scanning, "Indexing the image library...", ct);
            await indexer.IndexAsync(run.LibraryId, ct);

            // 3 + 4. Scan every photo (duplicates of the same photo only once), and compare each candidate in detail.
            var images = (await db.SourceImages.Where(i => i.LibraryId == run.LibraryId && !i.Missing && i.FileId != null)
                    .OrderBy(i => i.ExternalKey).ToListAsync(ct))
                .GroupBy(i => i.ContentHash).Select(g => g.FirstOrDefault(i => i.View is not null) ?? g.First()).ToList();
            run.TotalImages = images.Count;
            // A run resumed after a restart keeps what it had already done: those photos aren't scanned again, and
            // candidates found but not yet compared are compared now.
            var (alreadyScanned, pending) = await PrepareResumeAsync(run, ct);
            var toScan = images.Where(i => !alreadyScanned.Contains(i.Id)).ToList();
            await SetStatus(run, RunStatus.Scanning, alreadyScanned.Count > 0
                ? $"Resuming: {alreadyScanned.Count} of {images.Count} photos were already scanned..."
                : $"Scanning {images.Count} photos for the target kit...", ct);

            if (run.Economy)
            {
                // Economy scans in a batch and pre-screens the candidates as a set, so comparing waits for every scan.
                await ScanAsync(run, toScan, scanPrefix, features.ToDictionary(f => f.Id), shirt.SleeveLength, null, ct);
                await EnsureSomethingScannedAsync(run, ct);
                var candidates = await db.Sightings.Include(s => s.SourceImage).Include(s => s.Comparison)
                    .Where(s => s.RunId == run.Id && s.IsCandidate).ToListAsync(ct);
                run.CandidateCount = candidates.Count;
                run.ComparedCount = candidates.Count(c => c.Comparison is not null);
                // Candidates a resumed run already pre-screened keep that answer: ruled-out ones stay out, passed ones
                // go straight to the comparison.
                var stillToCompare = candidates.Where(c => c.Comparison is null && c.Prescreen != "Unlikely").ToList();
                var toPrescreen = stillToCompare.Where(c => c.Prescreen is null).ToList();
                var toCompare = stillToCompare.Where(c => c.Prescreen is not null).ToList();
                if (toPrescreen.Count > 0)
                    toCompare.AddRange(await PrescreenAsync(run, shirt, features, toPrescreen, ct));
                await SetStatus(run, RunStatus.Comparing, $"Comparing {toCompare.Count} candidate sightings feature by feature" +
                    (run.ComparedCount > 0 ? $" ({run.ComparedCount} reused from earlier runs)..." : "..."), ct);
                await CompareAsync(run, AsAsync(toCompare), compareSets, shirt.SleeveLength, ct);
            }
            else
            {
                // Each candidate is compared as soon as its photo's scan finds it, so comparing runs alongside
                // scanning instead of waiting for the last photo. One gate (MaxParallelRequests) covers both stages.
                var found = Channel.CreateUnbounded<Sighting>(new UnboundedChannelOptions { SingleReader = false, SingleWriter = false });
                foreach (var p in pending) found.Writer.TryWrite(p);
                var comparing = CompareAsync(run, found.Reader.ReadAllAsync(ct), compareSets, shirt.SleeveLength, ct);
                try
                {
                    await ScanAsync(run, toScan, scanPrefix, features.ToDictionary(f => f.Id), shirt.SleeveLength, found.Writer, ct);
                }
                catch
                {
                    // Let the comparisons already under way finish (or cancel) before the run is marked failed:
                    // they share this run's database context.
                    found.Writer.TryComplete();
                    try { await comparing; } catch { /* the scan's error is the one to report */ }
                    throw;
                }
                found.Writer.TryComplete();
                await SetStatus(run, RunStatus.Comparing, Progress(run, scanning: false), ct);
                await comparing;
                await EnsureSomethingScannedAsync(run, ct);
            }

            // 4b. Fine check: the photos still in the running, side by side with the reference at the same scale.
            await FineCheckAsync(run, shirt, features, compareSets, ct);

            // 5. Report
            await SetStatus(run, RunStatus.Reporting, "Writing the report...", ct);
            await ReportAsync(run, shirt, ct);

            run.FinishedUtc = DateTime.UtcNow;
            int notScanned = 0, notCompared = 0;
            if (run.CostCapReached)
            {
                notScanned = await db.ImageScans.CountAsync(s => s.RunId == run.Id && s.Error == CapSkipMessage, ct);
                notCompared = await db.Sightings.CountAsync(s => s.RunId == run.Id && s.IsCandidate && s.Comparison == null && s.Prescreen != "Unlikely", ct);
            }
            await SetStatus(run, RunStatus.Completed, FinishedMessage(run, notScanned, notCompared), ct);
        }
        catch (OperationCanceledException)
        {
            run.Error = "Cancelled (the API was stopped while this run was in progress).";
            run.FinishedUtc = DateTime.UtcNow;
            await SetStatus(run, RunStatus.Failed, run.Error, CancellationToken.None);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Run {RunId} failed", runId);
            run.Error = ex.Message;
            run.FinishedUtc = DateTime.UtcNow;
            await SetStatus(run, RunStatus.Failed, "Failed: " + ex.Message, CancellationToken.None);
        }
    }

    // ---- Stage 3 ------------------------------------------------------------------------------

    /// <summary>
    /// The scan judges the kit against the reference photos themselves, not just the typed details (which can be
    /// wrong). The text + reference photos are identical for every photo in the run, so they're prompt-cached.
    /// </summary>
    private static List<VisionPart> BuildScanPrefix(Shirt shirt)
    {
        var prefix = new List<VisionPart>
        {
            VisionPart.FromText(FingerprintService.DescribeShirt(shirt) + "\nFingerprint summary: " + FirstParagraph(shirt.FingerprintSummary)),
        };
        var refs = shirt.Images.OrderBy(i => ShirtViews.CloseUps.Contains(i.View)).ThenBy(i => i.View).ThenBy(i => i.Id).Take(4).ToList();
        for (var i = 0; i < refs.Count; i++)
        {
            prefix.Add(VisionPart.FromText($"Reference photo {i + 1} of the target shirt ({ShirtViews.Describe(refs[i].View)}):"));
            prefix.Add(VisionPart.FromImage(refs[i].FileId, cacheAfter: i == refs.Count - 1));
        }
        if (refs.Count == 0) prefix[0] = prefix[0] with { CacheAfter = true };
        return prefix;
    }

    /// <param name="found">
    /// Where to send each new candidate (once saved) for comparing straight away; null to compare after scanning.
    /// </param>
    private async Task ScanAsync(InvestigationRun run, List<SourceImage> images, List<VisionPart> prefix,
        IReadOnlyDictionary<int, ShirtFeature> features, string? shirtSleeve, ChannelWriter<Sighting>? found, CancellationToken ct)
    {
        var toScan = await ReuseEarlierScansAsync(run, images, features, found, ct);
        if (run.ReusedScans > 0)
            await SetStatus(run, RunStatus.Scanning, $"Reused {run.ReusedScans} earlier scans; scanning {toScan.Count} new photos...", ct);

        if (run.Economy)
        {
            await ScanBatchAsync(run, toScan, prefix, shirtSleeve, ct);
            return;
        }

        await WarmThenParallelAsync(toScan, ct,
            async (image, token) =>
            {
                using var trace = AiTraceScope.Begin(new(SourceImageId: image.Id));
                List<Sighting> rows = [];
                long tin = 0, tout = 0;
                decimal tcost = 0;
                var ok = false;
                string? error = null;
                var skipped = OverCap(run);
                if (skipped) error = CapSkipMessage;
                if (!skipped) try
                {
                    var parts = new List<VisionPart>(prefix)
                    {
                        VisionPart.FromText("MATCH PHOTOGRAPH TO SCAN:"),
                        VisionPart.FromImage(image.FileId!.Value, maxLongEdge: Opts.ScanImageEdge),
                        VisionPart.FromText(ImageMetaText(image)),
                    };
                    var result = await GatedAsync(() => vision.RequestAsync<ScanResult>("scan", Prompts.Scan, parts, Schemas.Scan, Opts.ScanEffort, token), token);
                    tin = result.InputTokens; tout = result.OutputTokens; tcost = result.CostUsd;
                    rows = ToSightings(run.Id, image, result.Value, shirtSleeve);
                    foreach (var r in rows) r.SourceImage = image;   // the comparison needs the photo's file and details
                    ok = true;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    error = ex.Message;
                    log.LogWarning(ex, "Scan failed for library photo {Id}", image.Id);
                }

                var candidates = rows.Where(r => r.IsCandidate).ToList();
                await WithDb(async () =>
                {
                    db.Sightings.AddRange(rows);
                    db.ImageScans.Add(new ImageScan { RunId = run.Id, SourceImageId = image.Id, ContentHash = image.ContentHash, Succeeded = ok, Error = Cut(error, 500) });
                    run.ScannedImages++;
                    run.SleeveExcluded += SleeveRuledOut(rows, shirtSleeve);
                    if (!ok && !skipped) run.FailedScans++;
                    if (skipped) run.CostCapReached = true;
                    if (found is not null) run.CandidateCount += candidates.Count;
                    run.InputTokens += tin; run.OutputTokens += tout; run.CostUsd += tcost;
                    run.StatusMessage = Progress(run, scanning: true);
                    await db.SaveChangesAsync(CancellationToken.None);
                });
                // Saved, so each candidate has its id: hand it to the comparisons now.
                foreach (var c in candidates) found?.TryWrite(c);
            });
    }

    /// <summary>
    /// Copies scans (and, when the fingerprint is unchanged, comparisons) of identical photos from earlier runs of
    /// this shirt with the same scan key. Returns the photos that still need scanning.
    /// </summary>
    private async Task<List<SourceImage>> ReuseEarlierScansAsync(InvestigationRun run, List<SourceImage> images,
        IReadOnlyDictionary<int, ShirtFeature> features, ChannelWriter<Sighting>? found, CancellationToken ct)
    {
        // A run started from scratch reuses nothing: every photo is scanned and compared again.
        if (run.FromScratch) return images;
        var prior = await db.ImageScans.AsNoTracking()
            .Where(s => s.Succeeded && s.RunId != run.Id && s.Run!.ShirtId == run.ShirtId && s.Run.ScanKey == run.ScanKey)
            .Select(s => new { s.RunId, s.SourceImageId, s.ContentHash, s.Run!.CompareKey })
            .ToListAsync(ct);
        if (prior.Count == 0) return images;

        var latestByHash = prior.GroupBy(p => p.ContentHash).ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.RunId).First());
        var reusable = images.Where(i => latestByHash.ContainsKey(i.ContentHash)).ToList();
        var runIds = reusable.Select(i => latestByHash[i.ContentHash].RunId).Distinct().ToList();
        var oldSightings = await db.Sightings.AsNoTracking()
            .Include(s => s.Comparison!).ThenInclude(c => c.Findings)
            .Where(s => runIds.Contains(s.RunId)).ToListAsync(ct);

        var copiedCandidates = new List<Sighting>();
        foreach (var image in reusable)
        {
            var p = latestByHash[image.ContentHash];
            var reuseComparison = p.CompareKey == run.CompareKey;
            foreach (var old in oldSightings.Where(s => s.RunId == p.RunId && s.SourceImageId == p.SourceImageId))
            {
                // A comparison the fine check rewrote is only reused by runs that use the fine check too; any other run
                // compares the photo afresh, so turning the fine check off really does bring back the plain comparison.
                // Nor is one made against another side of the shirt than the view now picked for the photo.
                var reuseThis = reuseComparison && CompareSides.Of(old.Comparison?.ComparedView) == CompareSides.Of(image.View) && (Opts.FineCheck || old.Comparison is null || !WasFineChecked(old.Comparison));
                var copy = CloneSighting(old, run.Id, image.Id, reuseThis, features);
                copy.SourceImage = image;
                if (copy.Comparison is not null) run.ReusedComparisons++;
                if (copy.IsCandidate) copiedCandidates.Add(copy);
                db.Sightings.Add(copy);
            }
            db.ImageScans.Add(new ImageScan
            {
                RunId = run.Id, SourceImageId = image.Id, ContentHash = image.ContentHash, Succeeded = true, ReusedFromRunId = p.RunId,
            });
            run.ScannedImages++;
            run.ReusedScans++;
        }
        if (found is not null)
        {
            run.CandidateCount += copiedCandidates.Count;
            run.ComparedCount += copiedCandidates.Count(c => c.Comparison is not null);
        }
        await WithDb(() => db.SaveChangesAsync(ct));
        // Copied candidates whose comparison couldn't be reused (the fingerprint changed) are compared straight away.
        foreach (var c in copiedCandidates.Where(c => c.Comparison is null)) found?.TryWrite(c);
        return images.Except(reusable).ToList();
    }

    /// <summary>
    /// Copies a sighting (and optionally its comparison) into a new run. A copied comparison is re-scored with the
    /// current <see cref="EvidenceScorer"/> rules, so reused results always follow the latest scoring.
    /// </summary>
    internal static Sighting CloneSighting(Sighting old, int runId, int sourceImageId, bool withComparison,
        IReadOnlyDictionary<int, ShirtFeature>? features = null)
    {
        var copy = CopySighting(old, runId, sourceImageId, withComparison);
        if (copy.Comparison is { } c && features is not null)
            Rescore(c, features);
        return copy;
    }

    /// <summary>
    /// Recomputes a comparison's verdict, matched-feature count, weights and explanation from its stored findings.
    /// The stored per-photo verdict is for display and assumes the shirt's washing isn't known; games and grades are
    /// always worked out afresh from the findings (<see cref="ScoreGames"/>) with the examiner's answers.
    /// </summary>
    public static void Rescore(Comparison c, IReadOnlyDictionary<int, ShirtFeature> features, bool patternVaries = true)
    {
        foreach (var f in c.Findings.Where(f => f.SameMarkAs is not null)) f.Weight = 0;
        var findings = c.Findings.Where(f => f.SameMarkAs is null && f.ShirtFeatureId is { } id && features.ContainsKey(id)).ToList();
        var scored = findings.Select(f => ToScored(f, features[f.ShirtFeatureId!.Value])).ToList();
        var sleeveMismatch = EvidenceScorer.SleeveLengthMismatch(c.ReferenceSleeveLength, c.ObservedSleeveLength);
        var outcome = EvidenceScorer.Score(scored, c.SightingConfirmed, sleeveMismatch, patternVaries, poppyMismatch: Poppies.Mismatch(c));
        c.Verdict = c.Review == ReviewStatus.Confirmed ? MatchVerdict.Match : outcome.Verdict;
        c.Score = outcome.Score;
        c.ScoringExplanation = c.Review == ReviewStatus.Confirmed
            ? outcome.Explanation + "\nCounted as a match: confirmed by the examiner, overriding the rules' verdict for this photo."
            : outcome.Explanation;
        for (var i = 0; i < findings.Count; i++) findings[i].Weight = outcome.Weights[i];
    }

    /// <summary>
    /// Results saved before the poppy, alignment and same-mark rules keep their old verdict: this scores the ones those
    /// rules can change again as they are read. Give it every photo of the run. No AI is used.
    /// </summary>
    internal static void ApplyCurrentRules(IEnumerable<Comparison> comparisons, IReadOnlyDictionary<int, ShirtFeature> features)
    {
        var all = comparisons.ToList();
        SameMarks.Link(all, features);
        foreach (var c in all.Where(c => Poppies.Mismatch(c) || c.Findings.Any(f => f.SameMarkAs is not null
                     || f.ShirtFeatureId is { } id && features.TryGetValue(id, out var feature) && FeatureAreas.IsAlignment(feature)
                     && FeatureAreas.AnswerOf(f) is FeatureAnswer.Match or FeatureAnswer.NoMatch)))
            Rescore(c, features);
    }

    public static ScoredFinding ToScored(FeatureFinding f, ShirtFeature feature) => f.ExaminerAnswer switch
    {
        FeatureAnswer.Match => new ScoredFinding(feature, FindingResult.Consistent, "High", "Matched, set by the examiner. " + FindingWording.Of(f), ByExaminer: true, SetByExaminer: true),
        FeatureAnswer.NoMatch => new ScoredFinding(feature, FindingResult.Inconsistent, "High", "Does not match, set by the examiner. " + FindingWording.Of(f), ByExaminer: true, SetByExaminer: true),
        FeatureAnswer.Partial => new ScoredFinding(feature, FindingResult.Consistent, "Low", "Partly matches, set by the examiner. " + FindingWording.Of(f), ByExaminer: true, SetByExaminer: true, Partial: true),
        FeatureAnswer.CantSee => new ScoredFinding(feature, FindingResult.NotVisible, "Low", "Unverifiable, set by the examiner.", ByExaminer: true, SetByExaminer: true),
        _ when f.Rejected => new ScoredFinding(feature, FindingResult.NotVisible, "Low", "Removed by the examiner."),
        // A clear reading stands as confirmed until the examiner unticks it on the results page (confirmed by default).
        _ => new ScoredFinding(feature, f.Result, f.Certainty, FindingWording.Of(f), ByExaminer: FeatureAreas.IsConfirmed(f, FeatureAreas.Of(feature))),
    };

    private static Sighting CopySighting(Sighting old, int runId, int sourceImageId, bool withComparison) => new()
    {
        RunId = runId,
        SourceImageId = sourceImageId,
        PositionInFrame = old.PositionInFrame,
        KitDescription = old.KitDescription,
        SquadNumber = old.SquadNumber,
        NameOnBack = old.NameOnBack,
        ViewAngle = old.ViewAngle,
        Visibility = old.Visibility,
        KitMatchesTarget = old.KitMatchesTarget,
        IdentityMatchesTarget = old.IdentityMatchesTarget,
        IsCandidate = old.IsCandidate,
        ShirtBox = old.ShirtBox,
        LandmarksJson = old.LandmarksJson,
        ContextClues = old.ContextClues,
        SleeveLength = old.SleeveLength,
        Comparison = !withComparison || old.Comparison is not { } c ? null : new Comparison
        {
            Verdict = c.Verdict,
            Score = c.Score,
            ModelConfidence = c.ModelConfidence,
            SightingConfirmed = c.SightingConfirmed,
            ReferenceSleeveLength = c.ReferenceSleeveLength,
            ObservedSleeveLength = c.ObservedSleeveLength,
            PoppyOnShirt = c.PoppyOnShirt,
            PoppyInPhoto = c.PoppyInPhoto,
            AngleAndConditions = c.AngleAndConditions,
            Assessment = c.Assessment,
            ScoringExplanation = c.ScoringExplanation,
            AdditionalObservationsJson = c.AdditionalObservationsJson,
            ComparedView = c.ComparedView,
            // An examiner's confirm/reject is about this photo against this shirt, so it carries over too.
            Review = c.Review,
            ReviewNote = c.ReviewNote,
            Findings = c.Findings.Select(f => new FeatureFinding
            {
                ShirtFeatureId = f.ShirtFeatureId, Result = f.Result, Certainty = f.Certainty, Observation = f.Observation, ExaminerObservation = f.ExaminerObservation, ExaminerObservationFor = f.ExaminerObservationFor, Weight = f.Weight,
                MatchBox = f.MatchBox, Rejected = f.Rejected,
            }).ToList(),
        },
    };

    internal static List<Sighting> ToSightings(int runId, SourceImage image, ScanResult scan, string? shirtSleeve = null)
    {
        var ctx = scan.Context;
        var clues = string.Join("; ", new[]
        {
            Label("Kits", ctx.TeamsOrKits), Label("Competition", ctx.CompetitionClues), Label("Venue", ctx.VenueClues),
            Label("Date/time", ctx.DateOrTimeClues), Label("Conditions", ctx.WeatherAndPitch), Label("Phase", ctx.MatchPhase),
        }.Where(s => s is not null));

        var rows = scan.Sightings.Select(s => new Sighting
        {
            RunId = runId,
            SourceImageId = image.Id,
            PositionInFrame = Cut(s.PositionInFrame, 300),
            KitDescription = Cut(s.KitDescription, 300),
            SquadNumber = Cut(s.SquadNumber, 10),
            NameOnBack = Cut(s.NameOnBack, 60),
            ViewAngle = s.ViewAngle,
            Visibility = Math.Clamp(s.Visibility, 1, 5),
            KitMatchesTarget = s.KitMatchesTarget,
            IdentityMatchesTarget = s.IdentityMatchesTarget,
            ContextClues = clues,
            ShirtBox = Boxes.Format(s.ShirtBox),
            LandmarksJson = LandmarkSet.From(null, s.LogoBox, s.CrestBox, s.SponsorBox, s.ShirtBox)?.ToJson(),
            SleeveLength = Sleeves.Observed(s.SleeveLength),
        }).ToList();

        // Candidates: anyone whose number/name visibly matches always goes forward, whatever the scan thought of the
        // kit - the detailed comparison is the place to rule them out, with reasons. Otherwise up to three players in
        // a plausible kit with an unreadable number (e.g. front-on shots) go forward.
        var eligible = rows.Where(r => !Sleeves.ScanRulesOut(shirtSleeve, r.SleeveLength)).ToList();
        var identified = eligible.Where(r => r.IdentityMatchesTarget == "Yes" && r.Visibility >= 2).ToList();
        var plausible = eligible.Where(r => r.KitMatchesTarget != "No" && r.IdentityMatchesTarget != "No" && r.Visibility >= 2).ToList();
        // A player the scan thinks is in the target kit outranks a "possibly", whatever the visibility: the three
        // slots shouldn't go to a sharp shot of the wrong team ahead of a slightly softer one of the right kit.
        var chosen = identified.Count > 0 ? identified
            : plausible.OrderByDescending(r => r.KitMatchesTarget == "Yes").ThenByDescending(r => r.Visibility).Take(3).ToList();
        foreach (var r in chosen) r.IsCandidate = true;
        return rows;
    }

    /// <summary>
    /// Why a photo that was scanned in a run never got a comparison, in words for the examiner, so photos don't
    /// silently disappear from the results. Null when the photo was compared.
    /// </summary>
    public static string? NotComparedReason(ImageScan? scan, IReadOnlyCollection<Sighting> sightings, bool compared, string? shirtSleeve, bool capReached)
    {
        if (compared) return null;
        if (scan is null || !scan.Succeeded)
            return scan?.Error == CapSkipMessage ? "Not scanned: the run reached its cost cap." : "This photo could not be scanned. Run the search again to retry it.";
        if (sightings.Count == 0)
            return "No player in your shirt's kit was found in this photo.";
        if (sightings.FirstOrDefault(s => s.Prescreen == "Unlikely") is { } pre)
            return "Ruled out by the pre-screen: " + (string.IsNullOrWhiteSpace(pre.PrescreenReason) ? "unlikely to be your shirt." : pre.PrescreenReason.Trim());
        if (sightings.Any(s => s.IsCandidate))
            return capReached ? "Not compared: the run reached its cost cap." : "Not compared.";
        if (sightings.FirstOrDefault(s => Sleeves.ScanRulesOut(shirtSleeve, s.SleeveLength) && s.IdentityMatchesTarget != "No") is { } sleeve)
            return $"Ruled out on sleeve length: the player's shirt is {Sleeves.Describe(sleeve.SleeveLength)}, and yours is {Sleeves.Describe(Sleeves.ShirtSleeve(shirtSleeve))}, so it is a different shirt.";
        if (sightings.All(s => s.IdentityMatchesTarget == "No"))
            return "Players found, but none with your shirt's number or name.";
        if (sightings.All(s => s.Visibility < 2))
            return "The shirt is too small or hidden in this photo to check.";
        return "Players found, but none in your shirt's kit.";
    }

    internal static int SleeveRuledOut(IEnumerable<Sighting> rows, string? shirtSleeve) =>
        rows.Count(r => Sleeves.ScanRulesOut(shirtSleeve, r.SleeveLength) && r.Visibility >= 2 && r.IdentityMatchesTarget != "No"
            && (r.IdentityMatchesTarget == "Yes" || r.KitMatchesTarget != "No"));

    // ---- Stage 4 ------------------------------------------------------------------------------

    /// <summary>What a match photo showing this side is compared with. <see cref="CompareSide.All"/> is the whole shirt.</summary>
    internal static CompareSet BuildCompareSet(Shirt shirt, List<ShirtFeature> features, CompareSide side, AlignmentPlan? plan, int cropEdge)
    {
        var refs = shirt.Images.OrderBy(i => i.View).ThenBy(i => i.Id).Select((img, i) => (Name: $"ref{i + 1}", Image: img))
            .Where(r => CompareSides.CanCompare(side, CompareSides.Of(r.Image.View))).ToList();
        var ofSide = CheckList.For(features.Where(f => CompareSides.CanCompare(side, CompareSides.Of(f, shirt.Images))), shirt.PatternVaries);
        // The features lined up are all on one reference photo: no use to a photo of the other side.
        var sidePlan = plan is not null && refs.Any(r => r.Image.FileId == plan.RefFileId) ? plan : null;
        return new CompareSet(side, ofSide, refs, sidePlan, BuildComparePrefix(shirt, ofSide, refs, sidePlan, cropEdge),
            side.HasFlag(CompareSide.Front) && CheckList.PatternNearLandmarks(LandmarkSet.Parse(shirt.LandmarksJson), ofSide, shirt.PatternVaries));
    }

    /// <summary>
    /// Everything up to and including the last reference photo is identical for every comparison of one side in the run,
    /// so it is cached after the first call and later calls only pay for the match photo.
    /// </summary>
    private static List<VisionPart> BuildComparePrefix(Shirt shirt, List<ShirtFeature> features, List<(string Name, ShirtImage Image)> refs,
        AlignmentPlan? plan, int cropEdge)
    {
        var prefix = new List<VisionPart> { VisionPart.FromText(FingerprintText(shirt, features)) };
        foreach (var (name, image) in refs)
        {
            prefix.Add(VisionPart.FromText($"Reference photo {name} of the target shirt: {ShirtViews.Describe(image.View)} (zoom name \"{name}\")."));
            prefix.Add(VisionPart.FromImage(image.FileId, cacheAfter: false));
        }
        // Full-resolution close-ups of the reference shirt around its fixed landmarks, natural and pattern-enhanced, when a
        // random pattern was recorded there. Each comparison gets the same areas of the match shirt.
        if (LandmarkSet.Parse(shirt.LandmarksJson) is { ImageId: { } lmId } lm && CheckList.PatternNearLandmarks(lm, features, shirt.PatternVaries) && refs.FirstOrDefault(r => r.Image.Id == lmId).Image is { } lmImage)
        {
            prefix.Add(VisionPart.FromText("REFERENCE SHIRT CLOSE-UPS around the fixed landmarks (the match shirt's matching close-ups follow the match photograph):"));
            foreach (var (key, label, region) in lm.Regions())
            {
                prefix.Add(VisionPart.FromText($"Reference, {label} [{key}] - natural colour:"));
                prefix.Add(VisionPart.FromCrop(lmImage.FileId, region));
                prefix.Add(VisionPart.FromText($"Reference, {label} [{key}] - pattern-enhanced:"));
                prefix.Add(VisionPart.FromCrop(lmImage.FileId, region, enhanced: true));
            }
        }
        // Close-ups of individual features on the reference shirt. Comparisons whose match shirt can be lined up
        // with the reference get the predicted spot of the same features on the match shirt. Being in the cached
        // prefix, these are paid for once per run, not once per comparison.
        if (plan is { Features.Count: > 0 })
        {
            prefix.Add(VisionPart.FromText("REFERENCE CLOSE-UPS OF INDIVIDUAL FEATURES (when the match shirt can be lined up with the " +
                "reference, the predicted spot of each feature on the match shirt follows the match photograph):"));
            foreach (var a in plan.Features)
            {
                prefix.Add(VisionPart.FromText($"Reference, feature #{a.Feature.Id} ({a.Feature.Category}) - {(a.Enhanced ? "pattern-enhanced" : "natural colour")}:"));
                prefix.Add(VisionPart.FromCrop(plan.RefFileId, a.RefCrop, enhanced: a.Enhanced, minLongEdge: cropEdge));
            }
        }
        // The marks, damage and patterns themselves, close up, so the AI knows exactly what to look for on the match shirt.
        var planned = plan?.Features.Select(a => a.Feature.Id).ToHashSet() ?? [];
        var evidence = features.Where(f => !planned.Contains(f.Id) && CheckList.IsEvidence(f, shirt.PatternVaries) && Boxes.Parse(f.RefBox) is not null
            && refs.Any(r => r.Image.Id == f.RefImageId)).Take(MaxEvidenceCloseUps).ToList();
        if (evidence.Count > 0)
            prefix.Add(VisionPart.FromText("REFERENCE CLOSE-UPS OF THE MARKS, DAMAGE AND PATTERNS TO FIND (look for each of these on the match shirt):"));
        foreach (var f in evidence)
        {
            var enhanced = CheckList.IsPattern(f);
            prefix.Add(VisionPart.FromText($"Reference, feature #{f.Id} ({f.Category}) - {(enhanced ? "pattern-enhanced" : "natural colour")}:"));
            prefix.Add(VisionPart.FromCrop(refs.First(r => r.Image.Id == f.RefImageId).Image.FileId, ShirtAlignment.Grow(Boxes.Parse(f.RefBox)!), enhanced: enhanced, minLongEdge: cropEdge));
        }
        prefix[^1] = prefix[^1] with { CacheAfter = true };
        return prefix;
    }

    /// <summary>Reference close-ups of single details sent with each comparison: about 600 image tokens each, cached for the run.</summary>
    private const int MaxEvidenceCloseUps = 12;

    /// <summary>The reference side of feature alignment: the landmarks, and the features that can be mapped from them.</summary>
    internal sealed record AlignmentPlan(LandmarkSet Reference, int RefFileId, double RefAspect, IReadOnlyList<AlignedFeature> Features);

    /// <param name="RefBox">The feature's box on the reference photo.</param>
    /// <param name="RefCrop">The reference close-up: the box with some surrounding landmarks.</param>
    /// <param name="Enhanced">Pattern features are shown pattern-enhanced; creases, marks and print natural.</param>
    internal sealed record AlignedFeature(ShirtFeature Feature, int[] RefBox, int[] RefCrop, bool Enhanced);

    /// <summary>
    /// Which features can be lined up: those located on the same reference photo as the landmarks (others, e.g. on
    /// the back, can't be mapped from front landmarks). Marks, damage and patterns first, then permanent, distinctive ones.
    /// </summary>
    internal static AlignmentPlan? PlanAlignment(Shirt shirt, IEnumerable<ShirtFeature> features, int max, Func<int, double?> aspectOf)
    {
        if (max <= 0 || LandmarkSet.Parse(shirt.LandmarksJson) is not { ImageId: { } lmId } lm) return null;
        if (shirt.Images.FirstOrDefault(i => i.Id == lmId) is not { } lmImage) return null;
        if (aspectOf(lmImage.FileId) is not { } aspect) return null;
        var chosen = features
            .Where(f => f.RefImageId == lmId && Boxes.Parse(f.RefBox) is not null)
            .OrderByDescending(f => CheckList.IsEvidence(f, shirt.PatternVaries))
            .ThenBy(f => f.Permanence == Permanence.Permanent ? 0 : 1).ThenByDescending(f => f.Distinctiveness).ThenBy(f => f.Id)
            .Take(max)
            .Select(f =>
            {
                var box = Boxes.Parse(f.RefBox)!;
                return new AlignedFeature(f, box, ShirtAlignment.Grow(box), f.Category == FeatureCategory.PatternAlignment);
            })
            .ToList();
        return chosen.Count == 0 ? null : new AlignmentPlan(lm, lmImage.FileId, aspect, chosen);
    }

    /// <summary>
    /// The match side: for each planned feature, where it should be on this sighting's shirt. Empty when the shirt
    /// can't be lined up (landmarks missing, e.g. a back view, or the fit was refused).
    /// </summary>
    internal static List<AlignedSpot> AlignSighting(AlignmentPlan? plan, Sighting sighting, double? matchAspect)
    {
        if (plan is null || matchAspect is not { } aspect) return [];
        var fit = ShirtAlignment.Fit(plan.Reference, LandmarkSet.Parse(sighting.LandmarksJson), plan.RefAspect, aspect);
        if (fit is null) return [];
        var shirtBox = Boxes.Parse(sighting.ShirtBox);
        // Wider than the reference close-up: the prediction is approximate, and the model is told to look around it.
        return plan.Features
            .Select(a => (Feature: a, MatchCrop: fit.Predict(a.RefBox, shirtBox, margin: 0.6, minMargin: 25)))
            .Where(x => x.MatchCrop is not null)
            .Select(x => new AlignedSpot(x.Feature, x.MatchCrop!, fit.Predict(x.Feature.RefBox, shirtBox, margin: 0, minMargin: 0)))
            .ToList();
    }

    /// <summary>
    /// Whether to look for the logo, crest and sponsor before comparing: only when they are used (features to line up),
    /// the scan didn't record them, and the photo doesn't show the back, where there are none.
    /// </summary>
    internal static bool NeedsLandmarks(AlignmentPlan? plan, Sighting sighting) =>
        plan is not null && LandmarkSet.Parse(sighting.LandmarksJson) is null
        && (sighting.SourceImage?.View is not null || !sighting.ViewAngle.StartsWith("Back", StringComparison.OrdinalIgnoreCase));

    /// <summary>Compares candidates as they arrive (from a list, or from the scans while they are still running).</summary>
    private async Task CompareAsync(InvestigationRun run, IAsyncEnumerable<Sighting> candidates,
        IReadOnlyDictionary<CompareSide, CompareSet> sets, string? shirtSleeve, CancellationToken ct)
    {
        await WarmThenParallelAsync(candidates, ct, async (sighting, token) =>
        {
            var set = sets[CompareSides.Of(sighting)];
            // Nothing recorded on this side of the shirt: no AI request, but the photo (and its game) still gets a result.
            if (set.Features.Count == 0)
            {
                var notCompared = NothingToCompare(sighting, shirtSleeve, set.Side);
                await WithDb(async () =>
                {
                    db.Comparisons.Add(notCompared);
                    run.ComparedCount++;
                    run.StatusMessage = Progress(run, scanning: run.Status == RunStatus.Scanning);
                    await db.SaveChangesAsync(CancellationToken.None);
                });
                return;
            }
            await set.WarmFirstAsync(async () =>
            {
                // Over the run's cost cap: leave this candidate unchecked (the report says how many were left).
                if (OverCap(run)) { run.CostCapReached = true; return; }
                using var trace = AiTraceScope.Begin(new(SourceImageId: sighting.SourceImageId, SightingId: sighting.Id));
                var matchFile = sighting.SourceImage!.FileId!.Value;
                // Economy scans don't record the logo, crest and sponsor: find them now, so the features can be lined up.
                if (run.Economy && NeedsLandmarks(set.Plan, sighting))
                {
                    var located = await LocateLandmarksAsync(sighting, token);
                    await WithDb(async () =>
                    {
                        sighting.LandmarksJson = located.Landmarks?.ToJson();
                        run.InputTokens += located.In; run.OutputTokens += located.Out; run.CostUsd += located.Cost;
                        await db.SaveChangesAsync(CancellationToken.None);
                    });
                }
                var aligned = AlignSighting(set.Plan, sighting, set.Plan is null ? null : imageLoader.AspectOf(matchFile));
                // Every picture of the match photo is named, so the model can give each finding's box in the picture it
                // saw the feature in; the box is mapped back onto the whole photo here, not by the model.
                var views = new ViewMap().Add("match", "match", size: imageLoader.ShownSize(matchFile, maxEdge: Opts.CompareMatchImageEdge));
                var parts = new List<VisionPart>(set.Prefix)
                {
                    VisionPart.FromText($"MATCH PHOTOGRAPH TO CHECK {ViewMap.Label("match")} (zoom name \"match\"):"),
                    VisionPart.FromImage(matchFile, maxLongEdge: Opts.CompareMatchImageEdge),
                };
                // Always include a full-resolution close-up of the player's shirt: in a wide match photo the shirt
                // may be only a few hundred pixels across, far too small to see the tonal pattern or creases.
                // When the features are lined up below, their own close-ups show the pattern where it matters, so the
                // pattern-enhanced copy of the whole shirt is left out (it's the most expensive picture here).
                if (Boxes.Parse(sighting.ShirtBox) is { } shirtBox)
                {
                    var closeUp = Expand(shirtBox, 60);
                    views.Add("closeup", "match", closeUp, imageLoader.ShownSize(matchFile, closeUp));
                    parts.Add(VisionPart.FromText($"CLOSE-UP of the player's shirt from the match photograph at full resolution {ViewMap.Label("closeup")} (match box [{string.Join(", ", closeUp)}]):"));
                    parts.Add(VisionPart.FromCrop(matchFile, closeUp));
                    if (aligned.Count == 0)
                    {
                        parts.Add(VisionPart.FromText($"The same close-up {ViewMap.Label("closeup")}, PATTERN-ENHANCED (greyscale, fine detail amplified, folds and shading removed) so the tonal fabric pattern shows as light lines:"));
                        parts.Add(VisionPart.FromCrop(matchFile, closeUp, enhanced: true));
                    }
                }
                if (aligned.Count > 0)
                {
                    parts.Add(VisionPart.FromText("ALIGNED FEATURE CLOSE-UPS from the match photograph: for each feature below, the spot where it " +
                        "should be on this shirt, predicted from where the logo, crest and sponsor sit. Set each beside the reference " +
                        "close-up of the same feature. The prediction is approximate, so look around the spot; the box is given so you can zoom nearby."));
                    foreach (var (a, crop, _) in aligned)
                    {
                        var name = ViewMap.FeatureView(a.Feature.Id);
                        views.Add(name, "match", crop, imageLoader.ShownSize(matchFile, crop, Opts.AlignedCropEdge));
                        parts.Add(VisionPart.FromText($"Match, predicted spot of feature #{a.Feature.Id} {ViewMap.Label(name)} (match box [{string.Join(", ", crop)}]) - {(a.Enhanced ? "pattern-enhanced" : "natural colour")}:"));
                        parts.Add(VisionPart.FromCrop(matchFile, crop, enhanced: a.Enhanced, minLongEdge: Opts.AlignedCropEdge));
                    }
                }
                // The same landmark areas on the match shirt (when a pattern was recorded there), to set beside the reference close-ups (which are of the front).
                // Six more full-size pictures, so economy runs leave them out: the lined-up close-ups above are enough there.
                if (set.ShowLandmarks && !run.Economy && LandmarkSet.Parse(sighting.LandmarksJson) is { } matchLm)
                {
                    foreach (var (key, label, region) in matchLm.Regions())
                    {
                        var name = $"landmark-{key}";
                        views.Add(name, "match", region, imageLoader.ShownSize(matchFile, region));
                        parts.Add(VisionPart.FromText($"Match shirt, {label} [{key}] {ViewMap.Label(name)} - natural colour:"));
                        parts.Add(VisionPart.FromCrop(matchFile, region));
                        parts.Add(VisionPart.FromText($"Match shirt, {label} [{key}] {ViewMap.Label(name)} - pattern-enhanced:"));
                        parts.Add(VisionPart.FromCrop(matchFile, region, enhanced: true));
                    }
                }
                parts.Add(
                    VisionPart.FromText(
                        $"Check the player at: {sighting.PositionInFrame}. Seen from: {SeenFrom(sighting)}. " +
                        $"Kit seen: {sighting.KitDescription}. Number: {Or(sighting.SquadNumber)}. Name: {Or(sighting.NameOnBack)}.\n" +
                        ImageMetaText(sighting.SourceImage)));
                var zoomable = set.RefImages.ToDictionary(r => r.Name, r => r.Image.FileId);
                zoomable["match"] = matchFile;

                Comparison? comparison = null;
                long tin = 0, tout = 0;
                decimal tcost = 0;
                var callId = Guid.Empty;
                try
                {
                    var result = await GatedAsync(() => vision.RequestAsync<CompareResult>("compare", Prompts.CompareInPlainEnglish, parts, Schemas.Compare, Opts.CompareEffort,
                        zoomable, aligned.Count > 0 ? Math.Min(Opts.CompareMaxZooms, Opts.CompareMaxZoomsAligned) : Opts.CompareMaxZooms, token), token);
                    tin = result.InputTokens; tout = result.OutputTokens; tcost = result.CostUsd; callId = result.CallId;
                    comparison = BuildComparison(sighting.Id, result.Value, set.Features.ToDictionary(f => f.Id), shirtSleeve, Boxes.Parse(sighting.ShirtBox),
                        views.AddZooms(result.ZoomViews), aligned);
                    comparison.ComparedView = sighting.SourceImage.View;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.LogWarning(ex, "Compare failed for sighting {Id}", sighting.Id);
                }

                await WithDb(async () =>
                {
                    if (comparison is not null) db.Comparisons.Add(comparison);
                    run.ComparedCount++;
                    run.InputTokens += tin; run.OutputTokens += tout; run.CostUsd += tcost;
                    run.StatusMessage = Progress(run, scanning: run.Status == RunStatus.Scanning);
                    await db.SaveChangesAsync(CancellationToken.None);
                    // The comparison only has an id once saved: point its AI log rows at it.
                    if (comparison is not null && callId != default)
                        await db.AiLogs.Where(l => l.CallId == callId)
                            .ExecuteUpdateAsync(s => s.SetProperty(l => l.ComparisonId, (int?)comparison.Id), CancellationToken.None);
                });
            }, token);
        });
    }

    /// <summary>The result for a photo of a side the shirt has no features on: no details compared, and no AI request.</summary>
    internal static Comparison NothingToCompare(Sighting sighting, string? shirtSleeve, CompareSide side)
    {
        var why = $"This photo shows the {CompareSides.Label(side)} of the shirt, and no details are recorded for the {CompareSides.Label(side)} of this shirt to compare it with.";
        var result = new CompareResult("Yes", "Unknown", string.IsNullOrWhiteSpace(sighting.SleeveLength) ? "Unknown" : sighting.SleeveLength, "", [], [], why, "Low");
        var c = BuildComparison(sighting.Id, result, new Dictionary<int, ShirtFeature>(), shirtSleeve);
        c.ComparedView = sighting.SourceImage?.View;
        return c;
    }

    /// <summary>The side the AI is told the photo shows: the view picked for it, otherwise as the scan read it.</summary>
    private static string SeenFrom(Sighting s) => s.SourceImage?.View is { } v ? CompareSides.Label(CompareSides.Of(v)) : s.ViewAngle;

    /// <summary>True when a box is centred on the spot (or just off it) and no more than twice, or less than half, its size.</summary>
    private static bool SameSpot(IReadOnlyList<int>? box, int[] spot) =>
        box is { Count: 4 } && Boxes.InRange(box) && Boxes.CentreNear(box, spot, margin: 0.1)
        && box[2] <= spot[2] * 2 && box[2] * 2 >= spot[2] && box[3] <= spot[3] * 2 && box[3] * 2 >= spot[3];

    public const string NoUniqueMatchNote = "Not a match automatically: no unique feature matched.";

    /// <param name="shirtBox">The player's shirt on the match photo (the scan's box); feature boxes far off it are dropped.</param>
    /// <param name="views">The pictures of the match photo the model was shown (and its zooms), to map each box from the
    /// picture it names onto the whole photo. Null: boxes are taken as whole-photo boxes.</param>
    /// <param name="features">The features the photo was compared on (only those of its own side, when a view is picked for it).</param>
    /// <param name="aligned">Where each lined-up feature should be on the match photo. A box missing, away from that spot or of
    /// quite another size is put on it, so both photos ring the same part of the shirt.</param>
    internal static Comparison BuildComparison(int sightingId, CompareResult r, IReadOnlyDictionary<int, ShirtFeature> features, string? shirtSleeve = null,
        int[]? shirtBox = null, ViewMap? views = null, IReadOnlyList<AlignedSpot>? aligned = null)
    {
        var reported = r.Findings.Where(f => features.ContainsKey(f.FeatureNumber))
            .GroupBy(f => f.FeatureNumber).ToDictionary(g => g.Key, g => g.First());

        // Every feature gets a finding; any the model skipped count as not visible.
        var scored = features.Values.Select(f => reported.TryGetValue(f.Id, out var x)
                ? new ScoredFinding(f, Enum.TryParse<FindingResult>(x.Result, out var res) ? res : FindingResult.NotVisible, x.Certainty, x.Observation)
                : new ScoredFinding(f, FindingResult.NotVisible, "Low", "Not assessed."))
            .ToList();

        // Boxes for the match photo. Any the model gave in pixels are put into thousandths first, on the boxes as given,
        // before mapping puts them all in range.
        var given = reported.Values.ToList();
        var boxes = given.Zip((views ?? new ViewMap()).InThousandths(given.Select(f => (f.BoxIn, (IReadOnlyList<int>?)f.Box)).ToList(), "match"))
            .ToDictionary(x => x.First.FeatureNumber, x => x.Second);
        // Each box from the picture it was given in onto the whole match photo. One given in a zoom of a reference
        // photo marks nothing on the match photo, so it is dropped.
        if (views is not null)
            foreach (var (id, b) in boxes.ToList())
                boxes[id] = views.ResolveOn("match", reported[id].BoxIn, b);
        // A feature box whose centre is off the player's shirt marks the wrong place (the model misjudged where a
        // close-up sits in the photo, or looked at another player): drop that box, keep the finding.
        if (shirtBox is { Length: 4 } && Boxes.InRange(shirtBox))
            foreach (var (id, b) in boxes.ToList())
                if (b is { Count: 4 } && Boxes.InRange(b) && !Boxes.CentreNear(b, shirtBox)) boxes[id] = null;
        foreach (var (a, _, spot) in aligned ?? [])
            if (spot is not null && boxes.TryGetValue(a.Feature.Id, out var b) && !SameSpot(b, spot))
                boxes[a.Feature.Id] = [.. spot];
        var referenceSleeve = Sleeves.ShirtSleeve(shirtSleeve) ?? r.ReferenceSleeveLength;
        var sleeveMismatch = EvidenceScorer.SleeveLengthMismatch(referenceSleeve, r.ObservedSleeveLength);
        var outcome = EvidenceScorer.Score(scored, r.SightingConfirmed != "No", sleeveMismatch,
            poppyMismatch: Poppies.Mismatch(r.PoppyOnShirt, r.PoppyInPhoto));
        // A photo where no unique feature matches can't count towards a photo match: it starts as Not a match on the
        // grading page (the examiner can still confirm it).
        var anyUniqueMatch = scored.Any(f => FeatureAreas.IsUnique(FeatureAreas.Of(f.Feature))
            && FeatureAreas.Answer(f.Result, f.Certainty) == FeatureAnswer.Match);
        return new Comparison
        {
            Review = anyUniqueMatch ? ReviewStatus.Unreviewed : ReviewStatus.Rejected,
            ReviewNote = anyUniqueMatch ? null : NoUniqueMatchNote,
            SightingId = sightingId,
            SightingConfirmed = r.SightingConfirmed != "No",
            ReferenceSleeveLength = referenceSleeve,
            ObservedSleeveLength = r.ObservedSleeveLength,
            PoppyOnShirt = Poppies.Known(r.PoppyOnShirt),
            PoppyInPhoto = Poppies.Known(r.PoppyInPhoto),
            Verdict = outcome.Verdict,
            Score = outcome.Score,
            ModelConfidence = r.Confidence,
            AngleAndConditions = r.AngleAndConditions,
            Assessment = r.OverallAssessment,
            ScoringExplanation = outcome.Explanation,
            AdditionalObservationsJson = JsonSerializer.Serialize(r.AdditionalObservations),
            Findings = scored.Select((f, i) => new FeatureFinding
            {
                ShirtFeatureId = f.Feature.Id,
                Result = f.Result,
                Certainty = f.Certainty,
                Observation = f.Observation,
                Weight = outcome.Weights[i],
                MatchBox = f.Result == FindingResult.NotVisible ? null : Boxes.Format(boxes.GetValueOrDefault(f.Feature.Id)),
            }).ToList(),
        };
    }

    // ---- Stage 5 ------------------------------------------------------------------------------

    /// <summary>
    /// Writes a finished run's report again from its existing comparisons (one AI call, no scanning or comparing),
    /// e.g. to give an older report the current bullet-point format and wording. Its cost is added to the run.
    /// </summary>
    public async Task RewriteReportAsync(int runId, CancellationToken ct)
    {
        var run = await db.Runs.FirstOrDefaultAsync(r => r.Id == runId, ct) ?? throw new KeyNotFoundException($"Run {runId} not found.");
        if (run.Status != RunStatus.Completed) throw new InvalidOperationException("Only a finished report can be rewritten.");
        using var trace = AiTraceScope.Begin(new(CompanyId: run.CompanyId, ShirtId: run.ShirtId, RunId: run.Id));
        vision = (await keys.VisionForCompanyAsync(run.CompanyId, ct)).WithModel(run.Model);
        var shirt = await db.Shirts.Include(s => s.Images).Include(s => s.Features)
            .AsNoTracking().FirstAsync(s => s.Id == run.ShirtId, ct);
        await ReportAsync(run, shirt, ct);
        await db.SaveChangesAsync(ct);
    }

    private async Task ReportAsync(InvestigationRun run, Shirt shirt, CancellationToken ct)
    {
        var comparisons = await db.Comparisons
            .Include(c => c.Sighting!).ThenInclude(s => s.SourceImage)
            .Include(c => c.Findings).ThenInclude(f => f.ShirtFeature)
            .Where(c => c.Sighting!.RunId == run.Id).AsNoTracking().ToListAsync(ct);

        ApplyCurrentRules(comparisons, shirt.Features.ToDictionary(f => f.Id));

        // Games the examiner excluded on the evidence page (saved with the report builder) are left out entirely,
        // so a rewritten report never mentions them.
        var excluded = ExcludedGames(run.ReportBuilderJson);
        var droppedGames = comparisons.Select(c => EventLabel(c.Sighting!.SourceImage!)).Where(excluded.Contains).Distinct().Count();
        comparisons = comparisons.Where(c => !excluded.Contains(EventLabel(c.Sighting!.SourceImage!))).ToList();

        var sb = new StringBuilder();
        sb.AppendLine(FingerprintService.DescribeShirt(shirt));
        sb.AppendLine($"Photos scanned: {run.TotalImages}. Candidate sightings compared: {comparisons.Count}.");
        if (droppedGames > 0)
            sb.AppendLine($"The examiner has excluded {droppedGames} game(s) from this report. They are not listed below: do not mention them.");
        if (run.SleeveExcluded > 0)
            sb.AppendLine($"Players in the target kit ruled out before comparing because their shirt's sleeve length differs from the target shirt's: {run.SleeveExcluded}.");
        sb.AppendLine();

        var games = ScoreGames(comparisons, shirt.Features.ToDictionary(f => f.Id), shirt.PatternVaries).ToDictionary(g => g.Game);
        foreach (var evt in comparisons.GroupBy(c => EventLabel(c.Sighting!.SourceImage!)).OrderBy(g => g.Key))
        {
            sb.AppendLine($"=== EVENT: {evt.Key} ===");
            if (games.TryGetValue(evt.Key, out var game))
                sb.AppendLine($"COMBINED RESULT (calculated by fixed rules, final): {VerdictText(game.Verdict)}: {game.PhotosCombined} matching photo(s), " +
                              $"{game.DistinctiveAgreements} different unique feature(s) matching ({game.NonMudAgreements} not mud or stains).");
            foreach (var c in evt.OrderByDescending(c => c.Score))
            {
                var img = c.Sighting!.SourceImage!;
                sb.AppendLine($"- Image id {img.Id} ({img.ExternalKey}): verdict {VerdictText(c.Verdict)}, {c.Score} unique feature(s) matching" +
                              (c.Review == ReviewStatus.Unreviewed ? "." : $", {(c.Review == ReviewStatus.Confirmed ? "confirmed" : "rejected")} by the examiner."));
                if (!string.IsNullOrWhiteSpace(img.Caption)) sb.AppendLine($"  Caption: {img.Caption}");
                if (!string.IsNullOrWhiteSpace(c.Sighting.ContextClues)) sb.AppendLine($"  Photo context: {c.Sighting.ContextClues}");
                sb.AppendLine($"  Assessment: {c.Assessment}");
                foreach (var f in c.Findings.Where(f => f.Result != FindingResult.NotVisible && !f.Rejected && f.SameMarkAs is null).OrderByDescending(f => Math.Abs(f.Weight)).Take(8))
                    sb.AppendLine($"  Feature #{f.ShirtFeatureId} [{(f.ShirtFeature is { } sf ? FeatureAreas.Label(FeatureAreas.Of(sf)) : "")}] {(f.ExaminerAnswer is { } set ? $"{set} (set by the examiner)" : $"{f.Result} ({f.Certainty})")}: {Cut(FindingWording.Of(f), 300)}");
                if (c.AdditionalObservationsJson != "[]")
                    sb.AppendLine($"  Other marks seen: {Cut(c.AdditionalObservationsJson, 600)}");
            }
            sb.AppendLine();
        }

        if (comparisons.Count == 0)
            sb.AppendLine("No photos contained a candidate sighting of the target shirt.");

        var result = await vision.RequestAsync<ReportResult>("report", Prompts.Report,
            [VisionPart.FromText(sb.ToString())], Schemas.Report, Opts.ReportEffort, ct);
        run.InputTokens += result.InputTokens; run.OutputTokens += result.OutputTokens; run.CostUsd += result.CostUsd;
        run.ReportJson = JsonSerializer.Serialize(result.Value);
    }

    /// <summary>The games (event labels) the examiner excluded, from the report builder's saved JSON.</summary>
    public static HashSet<string> ExcludedGames(string? builderJson)
    {
        var set = new HashSet<string>();
        if (string.IsNullOrWhiteSpace(builderJson)) return set;
        try
        {
            using var doc = JsonDocument.Parse(builderJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("excludedGames", out var games) && games.ValueKind == JsonValueKind.Array)
                foreach (var g in games.EnumerateArray())
                    if (g.ValueKind == JsonValueKind.String && g.GetString() is { Length: > 0 } s) set.Add(s);
        }
        catch (JsonException) { /* unreadable builder data: nothing excluded */ }
        return set;
    }

    // ---- Economy mode ---------------------------------------------------------------------------------

    /// <summary>Scans through the Batch API on the small economy model (half price, slower).</summary>
    private async Task ScanBatchAsync(InvestigationRun run, List<SourceImage> toScan, List<VisionPart> prefix, string? shirtSleeve, CancellationToken ct)
    {
        if (toScan.Count == 0) return;
        var items = toScan.Select(image => (image.Id.ToString(), (IReadOnlyList<VisionPart>)new List<VisionPart>(prefix)
        {
            VisionPart.FromText("MATCH PHOTOGRAPH TO SCAN:"),
            VisionPart.FromImage(image.FileId!.Value, maxLongEdge: Opts.ScanImageEdge),
            VisionPart.FromText(ImageMetaText(image)),
        })).ToList();

        await SetStatus(run, RunStatus.Scanning, toScan.Count >= Opts.BatchMinItems ? $"Economy: {toScan.Count} photos sent for batch scanning (can take minutes to hours)..." : $"Economy: scanning {toScan.Count} photos...", ct);
        var errors = new System.Collections.Concurrent.ConcurrentDictionary<string, string>();
        var results = await vision.RequestManyAsync<ScanResult>("scan", Opts.EconomyScanModel, Prompts.Scan, items, Schemas.Scan,
            Opts.EconomyScanEffort, (done, total) => SetStatus(run, RunStatus.Scanning, $"Economy: scanned {done}/{total} photos...", ct), ct, errors,
            itemTrace: id => new AiTrace(SourceImageId: int.Parse(id)));

        var failures = 0;
        await WithDb(async () =>
        {
            foreach (var image in toScan)
            {
                var r = results.GetValueOrDefault(image.Id.ToString());
                if (r is not null)
                {
                    // The cheap scan model finds the player reliably but places logo/crest/sponsor boxes badly; misplaced
                    // close-ups mislead the comparison (run 17 matched the wrong photo that way), so they are dropped.
                    var rows = ToSightings(run.Id, image, r.Value, shirtSleeve);
                    foreach (var row in rows) row.LandmarksJson = null;
                    run.SleeveExcluded += SleeveRuledOut(rows, shirtSleeve);
                    db.Sightings.AddRange(rows);
                    run.InputTokens += r.InputTokens; run.OutputTokens += r.OutputTokens; run.CostUsd += r.CostUsd;
                }
                else failures++;
                db.ImageScans.Add(new ImageScan
                {
                    RunId = run.Id, SourceImageId = image.Id, ContentHash = image.ContentHash, Succeeded = r is not null,
                    Error = r is null ? Cut(errors.GetValueOrDefault(image.Id.ToString()) ?? "The economy scan returned no usable answer (see the API log).", 500) : null,
                });
                run.ScannedImages++;
            }
            run.StatusMessage = $"Scanned {run.ScannedImages}/{run.TotalImages} photos" + (failures > 0 ? $" ({failures} could not be read)" : "");
            await db.SaveChangesAsync(CancellationToken.None);
        });
    }

    /// <summary>
    /// Economy pre-screen: a mid-size model with a few zooms compares the pattern around the logo, crest and
    /// sponsor on the match shirt against the reference close-ups of those areas. It finds those areas itself
    /// (the cheap scan's landmark boxes aren't reliable enough). Candidates it judges Unlikely are dropped;
    /// everything else goes on to the full comparison. Skipped when no random pattern was recorded in those areas: they
    /// look the same on every shirt of the kit, so they can't rule a photo out.
    /// </summary>
    private async Task<List<Sighting>> PrescreenAsync(InvestigationRun run, Shirt shirt, List<ShirtFeature> features, List<Sighting> candidates, CancellationToken ct)
    {
        var refLm = LandmarkSet.Parse(shirt.LandmarksJson);
        var refImage = refLm?.ImageId is { } lmId ? shirt.Images.FirstOrDefault(i => i.Id == lmId) : null;
        if (refLm is null || refImage is null || !CheckList.PatternNearLandmarks(refLm, features, shirt.PatternVaries))
            return candidates;   // nothing to pre-screen against: check all properly
        // The pre-screen only looks at areas on the landmarks' side: photos of another side go straight to the comparison.
        var otherSide = candidates.Where(c => !CompareSides.CanCompare(CompareSides.Of(c), CompareSides.Of(refImage.View))).ToList();
        candidates = candidates.Except(otherSide).ToList();
        if (candidates.Count == 0) return otherSide;

        const int edge = 900;
        var prefix = new List<VisionPart> { VisionPart.FromText(FingerprintService.DescribeShirt(shirt) + "\n\nREFERENCE SHIRT close-ups:") };
        foreach (var (key, label, region) in refLm.Regions())
        {
            prefix.Add(VisionPart.FromText($"Reference, {label} [{key}] - natural colour:"));
            prefix.Add(VisionPart.FromCrop(refImage.FileId, region, minLongEdge: edge));
            prefix.Add(VisionPart.FromText($"Reference, {label} [{key}] - pattern-enhanced:"));
            prefix.Add(VisionPart.FromCrop(refImage.FileId, region, enhanced: true, minLongEdge: edge));
        }
        prefix[^1] = prefix[^1] with { CacheAfter = true };

        await SetStatus(run, RunStatus.Comparing, $"Economy: pre-screening {candidates.Count} candidates on the pattern...", ct);
        var passed = new System.Collections.Concurrent.ConcurrentBag<Sighting>();
        var done = 0;
        await WarmThenParallelAsync(candidates, ct, async (c, token) =>
        {
            using var trace = AiTraceScope.Begin(new(SourceImageId: c.SourceImageId, SightingId: c.Id));
            var matchFile = c.SourceImage!.FileId!.Value;
            var parts = new List<VisionPart>(prefix)
            {
                VisionPart.FromText($"MATCH PHOTOGRAPH (zoom name \"match\"). The player to check: {c.PositionInFrame}."),
                VisionPart.FromImage(matchFile),
            };
            if (Boxes.Parse(c.ShirtBox) is { } sb)
            {
                parts.Add(VisionPart.FromText("Close-up of that player's shirt, natural and pattern-enhanced:"));
                parts.Add(VisionPart.FromCrop(matchFile, Expand(sb, 40), minLongEdge: 1200));
                parts.Add(VisionPart.FromCrop(matchFile, Expand(sb, 40), enhanced: true, minLongEdge: 1200));
            }

            VisionResult<PrescreenResult>? r = null;
            if (!OverCap(run)) try
            {
                r = await vision.RequestAsync<PrescreenResult>("prescreen", Prompts.Prescreen, parts, Schemas.Prescreen,
                    Opts.EconomyPrescreenEffort, new Dictionary<string, int> { ["match"] = matchFile }, Opts.EconomyPrescreenMaxZooms, token,
                    model: Opts.EconomyPrescreenModel);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "Pre-screen failed for sighting {Id}", c.Id);
            }

            await WithDb(async () =>
            {
                c.Prescreen = r?.Value.SameShirt ?? "Failed";
                c.PrescreenReason = r is not null ? Cut(r.Value.Reason, 300)
                    : OverCap(run) ? "Not checked: the run reached its cost cap." : "The pre-screen failed; checked in full instead.";
                if (r is not null) { run.InputTokens += r.InputTokens; run.OutputTokens += r.OutputTokens; run.CostUsd += r.CostUsd; }
                if (c.Prescreen == "Unlikely") run.PrescreenedOut++;
                else passed.Add(c);
                run.StatusMessage = $"Economy: pre-screened {++done}/{candidates.Count} candidates ({run.PrescreenedOut} ruled out)";
                await db.SaveChangesAsync(CancellationToken.None);
            });
        });
        return [.. passed, .. otherSide];
    }
    // ---- helpers ------------------------------------------------------------------------------

    /// <summary>
    /// Applies the game rules (<see cref="GameScorer"/>) to every game in a run, straight from the stored findings.
    /// </summary>
    /// <param name="washed">The examiner's answer, once given: it decides whether mud counts and whether marks missing on the shirt contradict.</param>
    public static List<GameScore> ScoreGames(IEnumerable<Comparison> comparisons, IReadOnlyDictionary<int, ShirtFeature> features,
        bool patternVaries = true, bool? washed = null, bool humanDecisions = false) =>
        comparisons
            .GroupBy(c => EventLabel(c.Sighting!.SourceImage!))
            .Select(g =>
            {
                var image = g.First().Sighting!.SourceImage!;
                return GameScorer.Score(g.Key, g.Select(c => new GamePhoto(c.Id, c.Review,
                        c.Findings.Where(f => f.SameMarkAs is null && f.ShirtFeatureId is int fid && features.ContainsKey(fid))
                            .Select(f => ToScored(f, features[f.ShirtFeatureId!.Value])).ToList(),
                        c.Sighting!.SourceImage!.PictureHash, c.SightingConfirmed,
                        EvidenceScorer.SleeveLengthMismatch(c.ReferenceSleeveLength, c.ObservedSleeveLength),
                        MissingMarks.Of(c).Count, Poppies.Mismatch(c))).ToList(),
                    image.EventName, image.EventDate, patternVaries, washed, humanDecisions);
            })
            .ToList();

    public static ReportResult WithCodeVerdicts(ReportResult report, IEnumerable<Comparison> comparisons, IReadOnlyList<GameScore> games)
    {
        var gameOfImage = comparisons.GroupBy(c => c.Sighting!.SourceImage!.Id)
            .ToDictionary(g => g.Key, g => EventLabel(g.First().Sighting!.SourceImage!));
        var byName = games.ToDictionary(g => g.Game);
        var events = report.Events.Select(e =>
        {
            var name = e.SupportingImageIds.Concat(e.ConflictingImageIds)
                .Where(gameOfImage.ContainsKey).Select(id => gameOfImage[id])
                .GroupBy(n => n).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault()
                ?? (byName.ContainsKey(e.EventLabel) ? e.EventLabel : null);
            if (name is null || !byName.TryGetValue(name, out var game)) return e;
            return e with { Game = game.Game, Verdict = game.Verdict, Score = game.Score, Confidence = ConfidenceFor(game.Verdict) };
        }).ToList();
        return report with { Events = events };
    }

    private static string VerdictText(MatchVerdict v) => v switch
    {
        MatchVerdict.Match => "Match",
        MatchVerdict.ProbableMatch => "Photo-matched (1–2 photos)",
        MatchVerdict.Inconclusive => "Inconclusive",
        _ => "Not a match",
    };

    internal static string ConfidenceFor(MatchVerdict v) => v switch
    {
        MatchVerdict.Match => "Confirmed",
        MatchVerdict.ProbableMatch => "Strong",
        MatchVerdict.Inconclusive => "Weak",
        _ => "Excluded",
    };

    public static string EventLabel(SourceImage i) =>
        (i.EventName, i.EventDate) switch
        {
            ({ Length: > 0 } n, { } d) => $"{n} ({d:yyyy-MM-dd})",
            ({ Length: > 0 } n, null) => n,
            (_, { } d) => $"Unknown event on {d:yyyy-MM-dd}",
            _ => "Unknown event",
        };

    private static string FingerprintText(Shirt shirt, List<ShirtFeature> features)
    {
        var sb = new StringBuilder();
        sb.AppendLine(FingerprintService.DescribeShirt(shirt));
        sb.AppendLine();
        sb.AppendLine("FINGERPRINT (check every numbered feature, in this order: the ones that matter most come first):");
        foreach (var f in features)
            sb.AppendLine($"#{f.Id} [{FeatureAreas.Label(FeatureAreas.Of(f))}; {f.Category}; {f.Permanence}; best seen from {Or(f.BestViews)}] " +
                          $"Where: {f.Region}. What: {f.Description}{(f.UserVerified ? " (verified by examiner)" : "")}");
        return sb.ToString();
    }

    private static string ImageMetaText(SourceImage i)
    {
        var bits = new List<string>();
        if (!string.IsNullOrWhiteSpace(i.EventName)) bits.Add($"Event: {i.EventName}");
        if (i.EventDate is { } d) bits.Add($"Date: {d:yyyy-MM-dd}");
        if (!string.IsNullOrWhiteSpace(i.Caption)) bits.Add($"Caption: {i.Caption}");
        return bits.Count == 0 ? "No metadata supplied with this photo." : "Photo metadata (may be wrong): " + string.Join("; ", bits);
    }

    private async Task SetStatus(InvestigationRun run, RunStatus status, string message, CancellationToken ct)
    {
        await WithDb(async () =>
        {
            run.Status = status;
            run.StatusMessage = message;
            await db.SaveChangesAsync(ct);
        });
    }

    /// <summary>
    /// Runs the first item on its own, then the rest in parallel. The first request writes the prompt cache (shirt
    /// details + reference photos); starting several at once would make each of them pay to write it.
    /// </summary>
    private async Task WarmThenParallelAsync<T>(IReadOnlyList<T> items, CancellationToken ct, Func<T, CancellationToken, ValueTask> body)
    {
        if (items.Count == 0) return;
        await body(items[0], ct);
        await Parallel.ForEachAsync(items.Skip(1),
            new ParallelOptions { MaxDegreeOfParallelism = Opts.MaxParallelRequests, CancellationToken = ct }, body);
    }

    /// <summary>The same for items that arrive over time: the first alone (it writes the cache), then the rest in parallel.</summary>
    private Task WarmThenParallelAsync<T>(IAsyncEnumerable<T> items, CancellationToken ct, Func<T, CancellationToken, ValueTask> body) =>
        WarmThenParallelAsync(items, Opts.MaxParallelRequests, ct, body);

    internal static async Task WarmThenParallelAsync<T>(IAsyncEnumerable<T> items, int degree, CancellationToken ct,
        Func<T, CancellationToken, ValueTask> body)
    {
        await using var e = items.GetAsyncEnumerator(ct);
        if (!await e.MoveNextAsync()) return;
        await body(e.Current, ct);
        await Parallel.ForEachAsync(Rest(e),
            new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, degree), CancellationToken = ct }, body);

        static async IAsyncEnumerable<T> Rest(IAsyncEnumerator<T> e)
        {
            while (await e.MoveNextAsync()) yield return e.Current;
        }
    }

    internal static async IAsyncEnumerable<T> AsAsync<T>(IEnumerable<T> items)
    {
        foreach (var item in items) yield return item;
        await Task.CompletedTask;
    }

    /// <summary>
    /// One Claude request, once a slot is free. Scans and comparisons run at the same time, so they share this gate:
    /// together they never send more than <see cref="ClaudeOptions.MaxParallelRequests"/> requests at once.
    /// </summary>
    private async Task<TResult> GatedAsync<TResult>(Func<Task<TResult>> request, CancellationToken ct)
    {
        await _apiGate.WaitAsync(ct);
        try { return await request(); }
        finally { _apiGate.Release(); }
    }

    /// <summary>The run's progress line: scans and comparisons while both are going, comparisons after that.</summary>
    internal static string Progress(InvestigationRun r, bool scanning)
    {
        var compared = (r.CandidateCount > 0 ? $"compared {r.ComparedCount}/{r.CandidateCount} candidates" : "no candidates yet") +
            (r.SleeveExcluded > 0 ? $" ({r.SleeveExcluded} ruled out on sleeve length)" : "");
        if (!scanning) return char.ToUpper(compared[0]) + compared[1..];
        return $"Scanned {r.ScannedImages}/{r.TotalImages} photos" +
               (r.FailedScans > 0 ? $" ({r.FailedScans} could not be read)" : "") + " · " + compared;
    }

    /// <summary>Never report "no matches" when the photos weren't actually looked at.</summary>
    private async Task EnsureSomethingScannedAsync(InvestigationRun run, CancellationToken ct)
    {
        var scans = await db.ImageScans.Where(s => s.RunId == run.Id).ToListAsync(ct);
        var failed = scans.Where(s => !s.Succeeded && s.Error != CapSkipMessage).ToList();
        if (failed.Count > 0 && failed.Count == scans.Count)
            throw new InvalidOperationException($"None of the {scans.Count} photos could be scanned: {failed[0].Error ?? "unknown error"}");
        run.FailedScans = failed.Count;
    }

    /// <summary>Grows a box (thousandths) by a margin on every side, staying inside the image.</summary>
    internal static int[] Expand(int[] b, int margin)
    {
        var x = Math.Max(0, b[0] - margin); var y = Math.Max(0, b[1] - margin);
        var r = Math.Min(1000, b[0] + b[2] + margin); var bottom = Math.Min(1000, b[1] + b[3] + margin);
        return [x, y, r - x, bottom - y];
    }

    /// <summary>A hash of everything a stage's answer depends on. Trailing empty parts (unset options) are left out.</summary>
    internal static string Key(params string[] parts)
    {
        var end = parts.Length;
        while (end > 0 && parts[end - 1] == "") end--;
        var used = parts[..end];
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\u001f", used))));
    }

    /// <summary>A non-default photo size changes what the model sees, so it goes into the stage's key.</summary>
    private static string Edge(int? edge) => edge is > 0 ? $"edge {edge}" : "";

    /// <summary>
    /// For a run resumed after a restart: the photos it already scanned (skipped this time), and its candidates that
    /// still need comparing. Scans that failed are cleared so those photos are tried again, and the counters are put
    /// back in line with what is saved. A fresh run has nothing saved, so both come back empty.
    /// </summary>
    private async Task<(HashSet<int> Scanned, List<Sighting> Pending)> PrepareResumeAsync(InvestigationRun run, CancellationToken ct)
    {
        var scans = await db.ImageScans.Where(s => s.RunId == run.Id).ToListAsync(ct);
        if (scans.Count == 0) return ([], []);

        db.ImageScans.RemoveRange(scans.Where(s => !s.Succeeded));
        var scanned = scans.Where(s => s.Succeeded).Select(s => s.SourceImageId).ToHashSet();
        var candidates = await db.Sightings.Include(s => s.SourceImage).Include(s => s.Comparison)
            .Where(s => s.RunId == run.Id && s.IsCandidate).ToListAsync(ct);
        run.ScannedImages = scanned.Count;
        run.FailedScans = 0;
        run.CostCapReached = false;
        run.CandidateCount = candidates.Count;
        run.ComparedCount = candidates.Count(c => c.Comparison is not null);
        await WithDb(() => db.SaveChangesAsync(ct));
        log.LogInformation("Run {RunId} resumed: {Scanned} photos already scanned, {Compared} of {Candidates} candidates compared",
            run.Id, scanned.Count, run.ComparedCount, candidates.Count);

        // Economy runs load their candidates from the database after scanning, so only full-price runs need these.
        var pending = run.Economy ? [] : candidates.Where(c => c.Comparison is null).ToList();
        return (scanned, pending);
    }

    /// <summary>The error stored on a photo that wasn't scanned because the run reached its cost cap.</summary>
    internal const string CapSkipMessage = "Skipped: the run reached its cost cap.";

    /// <summary>True once the run has spent its cost cap (if it has one): nothing more is sent to Claude.</summary>
    internal static bool OverCap(InvestigationRun run) => run.CostCapUsd is { } cap && run.CostUsd >= cap;

    /// <summary>The run's closing status line, saying what was left undone if it stopped at its cost cap.</summary>
    internal static string FinishedMessage(InvestigationRun run, int notScanned = 0, int notCompared = 0)
    {
        if (!run.CostCapReached) return "Finished.";
        var left = new List<string>();
        if (notScanned > 0) left.Add($"{notScanned} photo(s) not scanned");
        if (notCompared > 0) left.Add($"{notCompared} candidate(s) not compared");
        return $"Finished early: reached the cost cap of ${run.CostCapUsd:0.00}" + (left.Count > 0 ? $" ({string.Join(", ", left)})." : ".") +
               " Run it again with a higher cap to check the rest; finished work is reused.";
    }

    /// <summary>A stable text form of a prompt prefix: its text plus the reference photo files it includes.</summary>
    private static string Describe(List<VisionPart> parts) =>
        string.Join("\n", parts.Select(p => p.ImageFileId is { } f ? $"[image {f}]" : p.Text));

    private async Task WithDb(Func<Task> action)
    {
        await _dbLock.WaitAsync();
        try { await action(); }
        finally { _dbLock.Release(); }
    }

    private static string? Label(string label, string value) => string.IsNullOrWhiteSpace(value) ? null : $"{label}: {value}";
    private static string Or(string? s) => string.IsNullOrWhiteSpace(s) ? "not readable" : s;
    private static string Cut(string? s, int n) => s is null ? "" : s.Length <= n ? s : s[..n];
    private static string FirstParagraph(string? s) => s?.Split("\n\n")[0] ?? "";
}
