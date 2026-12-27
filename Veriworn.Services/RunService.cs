using System.Text.Json;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;
using Veriworn.Services.Models.Runs;
using Veriworn.Services.Storage;
using Veriworn.Services.Vision;

namespace Veriworn.Services;

public sealed class RunService(
    VeriwornDbContext db,
    IInvestigationRunner runner,
    Channel<int> queue,
    IFileStore files,
    ICurrentUser currentUser, ICurrentCompany currentCompany) : IRunService
{
    private const int MaxBuilderChars = 5_000_000;
    private static readonly MatchVerdict[] VerdictOrder = [MatchVerdict.Match, MatchVerdict.ProbableMatch, MatchVerdict.Inconclusive, MatchVerdict.NotMatch];

    public async Task<List<ApiRunSummaryResponse>> ListAsync(int? shirtId = null)
    {
        if (shirtId is int sid)
            return await db.Runs.Where(r => r.ShirtId == sid && r.CompanyId == currentCompany.Id)
                .OrderByDescending(r => r.Id).Select(RunMapper.ToSummary).ToListAsync();
        var cid = currentCompany.Id;
        return await db.Runs.Where(r => r.CompanyId == cid).OrderByDescending(r => r.Id).Take(100).Select(RunMapper.ToSummary).ToListAsync();
    }

    public async Task<ServiceResult<ApiIdResponse>> CreateAsync(ApiCreateRunRequest request)
    {
        var uid = currentUser.Id;
        // The shirt and the library must both belong to this company.
        var shirt = await db.Shirts.FirstOrDefaultAsync(s => s.Id == request.ShirtId && s.CompanyId == currentCompany.Id);
        if (shirt?.CompanyId is not { } cid) return ServiceError.BadRequest("Unknown shirt.");
        if (!await db.Libraries.AnyAsync(l => l.Id == request.LibraryId && l.CompanyId == cid))
            return ServiceError.BadRequest("Unknown library. The shirt and the photo library must belong to the same company.");
        if (!await db.ShirtImages.AnyAsync(i => i.ShirtId == request.ShirtId)) return ServiceError.BadRequest("Upload reference photos of the shirt first.");
        if (LookFor.IsMissing(shirt.Notes)) return ServiceError.BadRequest(LookFor.Required);
        var model = string.IsNullOrWhiteSpace(request.Model) ? null : request.Model.Trim();
        if (model is not null && !Pricing.Models.Contains(model))
            return ServiceError.BadRequest($"Unknown AI model. Choose one of: {string.Join(", ", Pricing.Models)}.");
        var run = new InvestigationRun
        {
            ShirtId = request.ShirtId, LibraryId = request.LibraryId, Economy = request.Economy, FromScratch = request.FromScratch, Model = model,
            CostCapUsd = request.CostCapUsd is > 0 ? request.CostCapUsd : null,
            OwnerId = uid, CompanyId = cid, StatusMessage = "Waiting to start...",
        };
        db.Runs.Add(run);
        // The run analyses any shirt that isn't Ready before it starts searching. From scratch includes the shirt itself, so its
        // details and circles are redone too.
        if ((request.Reanalyse || request.FromScratch) && shirt.FingerprintStatus == FingerprintStatus.Ready) shirt.FingerprintStatus = FingerprintStatus.None;
        await db.SaveChangesAsync();
        await queue.Writer.WriteAsync(run.Id);
        return new ApiIdResponse(run.Id);
    }

    public async Task<ServiceResult<ApiRunDetailResponse>> GetAsync(int id)
    {
        var run = await db.Runs.Include(r => r.Shirt).Include(r => r.Library).AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id && r.CompanyId == currentCompany.Id);
        if (run is null) return ServiceError.NotFound();

        var features = await db.ShirtFeatures.Where(f => f.ShirtId == run.ShirtId).AsNoTracking().ToDictionaryAsync(f => f.Id);
        var comparisons = await db.Comparisons
            .Include(c => c.Sighting!).ThenInclude(s => s.SourceImage)
            .Include(c => c.Findings)
            .Where(c => c.Sighting!.RunId == id).AsNoTracking().ToListAsync();
        InvestigationRunner.ApplyCurrentRules(comparisons, features);

        var items = comparisons
            .OrderBy(c => Array.IndexOf(VerdictOrder, c.Verdict)).ThenByDescending(c => c.Score)
            .Select(c => c.ToResponse(features))
            .ToList();

        // Each game's combined verdict: its photos' evidence pooled detail by detail (see GameScorer).
        var games = InvestigationRunner.ScoreGames(comparisons, features);

        // A light candidate list so the run page can show sightings being processed live (compared ones with
        // their verdict, the rest still pending) while a run is comparing.
        var compBySighting = comparisons.ToDictionary(c => c.Sighting!.Id);
        var candidates = (await db.Sightings.Include(s => s.SourceImage)
                .Where(s => s.RunId == id && s.IsCandidate).AsNoTracking().ToListAsync())
            .Select(s => s.ToCandidate(compBySighting.GetValueOrDefault(s.Id)))
            .OrderByDescending(x => x.Compared).ThenByDescending(x => x.Score)
            .ToList();

        // Photos the run scanned but never compared, with the reason, so none silently disappear from the results.
        List<ApiNotComparedPhotoResponse>? notCompared = null;
        if (run.Status == RunStatus.Completed)
        {
            var scans = await db.ImageScans.Include(s => s.SourceImage).Where(s => s.RunId == id).AsNoTracking().ToListAsync();
            var sightings = (await db.Sightings.Where(s => s.RunId == id).AsNoTracking().ToListAsync())
                .ToLookup(s => s.SourceImageId);
            var comparedImages = comparisons.Select(c => c.Sighting!.SourceImageId).ToHashSet();
            notCompared = scans
                .GroupBy(s => s.SourceImageId).Select(g => g.OrderByDescending(s => s.Succeeded).First())
                .Where(s => s.SourceImage is not null)
                .Select(s => (Scan: s, Reason: InvestigationRunner.NotComparedReason(s, sightings[s.SourceImageId].ToList(),
                    comparedImages.Contains(s.SourceImageId), run.Shirt!.SleeveLength, run.CostCapReached)))
                .Where(x => x.Reason is not null)
                .Select(x => new ApiNotComparedPhotoResponse(x.Scan.SourceImageId, x.Scan.SourceImage!.ExternalKey,
                    InvestigationRunner.EventLabel(x.Scan.SourceImage!), x.Reason!))
                .OrderBy(x => x.Game).ThenBy(x => x.ImageId)
                .ToList();
        }

        var referenceImages = await db.ShirtImages.Where(i => i.ShirtId == run.ShirtId).OrderBy(i => i.View).ThenBy(i => i.Id)
            .Select(RunMapper.ToReferenceImage).ToListAsync();

        return new ApiRunDetailResponse(
            run.Id, run.CompanyId, run.Status, run.StatusMessage, run.Error, run.CreatedUtc, run.StartedUtc, run.FinishedUtc,
            run.TotalImages, run.ScannedImages, run.CandidateCount, run.ComparedCount, run.InputTokens, run.OutputTokens,
            run.ReusedScans, run.ReusedComparisons, run.Economy, run.PrescreenedOut, run.CostUsd, run.FailedScans,
            run.Shirt!.ToRunShirt(),
            RunMapper.ToShirtLandmarks(run.Shirt!.LandmarksJson),
            // Where a linked folder is on the server is only a site admin's business.
            run.Library!.ToRunLibrary() with { Location = currentUser.IsSiteAdmin ? run.Library!.Location : "" },
            features.Values.Count(f => !f.Archived && !f.Disabled),
            referenceImages,
            run.ReportJson is null || JsonSerializer.Deserialize<ReportResult>(run.ReportJson) is not { } report ? null
                : InvestigationRunner.WithCodeVerdicts(report, comparisons, games),
            items,
            games,
            candidates,
            run.CostCapUsd,
            run.CostCapReached,
            run.SleeveExcluded,
            run.Model,
            notCompared);
    }

    public async Task<ServiceResult<string>> GetBuilderAsync(int id)
    {
        var run = await db.Runs.AsNoTracking().Where(r => r.Id == id && r.CompanyId == currentCompany.Id)
            .Select(r => new { r.ReportBuilderJson }).FirstOrDefaultAsync();
        if (run is null) return ServiceError.NotFound();
        return run.ReportBuilderJson ?? "null";
    }

    public async Task<ServiceResult> SaveBuilderAsync(int id, string json)
    {
        var run = await FindAsync(id);
        if (run is null) return ServiceError.NotFound();
        if (json.Length > MaxBuilderChars) return ServiceError.BadRequest("The report is too large to save (is the signature image very big?).");
        try { using var _ = JsonDocument.Parse(json); } catch (JsonException) { return ServiceError.BadRequest("Invalid report builder data."); }
        run.ReportBuilderJson = json;
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult<ApiRewriteReportResponse>> RewriteReportAsync(int id, CancellationToken ct)
    {
        var run = await db.Runs.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id && r.CompanyId == currentCompany.Id, ct);
        if (run is null) return ServiceError.NotFound();
        if (run.Status != RunStatus.Completed) return ServiceError.BadRequest("Only a finished report can be rewritten.");
        var before = run.CostUsd;
        await runner.RewriteReportAsync(id, ct);
        var after = await db.Runs.AsNoTracking().Where(r => r.Id == id).Select(r => r.CostUsd).FirstAsync(ct);
        return new ApiRewriteReportResponse(after - before);
    }

    public async Task<ServiceResult<ApiFileResponse>> GetEvidencePackAsync(int id)
    {
        var run = await db.Runs.Include(r => r.Shirt!).ThenInclude(s => s.Images).Include(r => r.Shirt!).ThenInclude(s => s.Features)
            .AsNoTracking().FirstOrDefaultAsync(r => r.Id == id && r.CompanyId == currentCompany.Id);
        if (run is null) return ServiceError.NotFound();
        if (run.Status != RunStatus.Completed) return ServiceError.BadRequest("The evidence pack is ready once the run has finished.");

        var comparisons = await db.Comparisons.AsNoTracking()
            .Include(c => c.Findings)
            .Include(c => c.Sighting!).ThenInclude(s => s.SourceImage)
            .Where(c => c.Sighting!.RunId == id)
            .ToListAsync();
        var features = run.Shirt!.Features.ToDictionary(f => f.Id);
        InvestigationRunner.ApplyCurrentRules(comparisons, features);
        var shirt = run.Shirt!;

        using var buffer = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(buffer, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
        {
            void Text(string name, string content)
            {
                var e = zip.CreateEntry(name, System.IO.Compression.CompressionLevel.Optimal);
                using var w = new StreamWriter(e.Open(), new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
                w.Write(content);
            }
            void Photo(string name, int? fileId)
            {
                if (fileId is not int id || files.Read(id) is not { Length: > 0 } bytes) return;
                // Photos are already compressed: storing them as they are is as small and much faster.
                var e = zip.CreateEntry(name, System.IO.Compression.CompressionLevel.NoCompression);
                using var s = e.Open();
                s.Write(bytes);
            }

            Text("README.txt", string.Join("\r\n",
                $"Evidence pack for report {id}: {shirt.Title}",
                $"Created {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC from the analysis finished {run.FinishedUtc:yyyy-MM-dd HH:mm} UTC.",
                "",
                "photos.csv          every match photo that was checked in detail: game, verdict, score and the examiner's decision",
                "findings.csv        each photo checked feature by feature: result, certainty, weight in the score and what was seen",
                "fingerprint.csv     the shirt's identifying features (the numbers used in findings.csv)",
                "report.json         the written report",
                "match-photos/       the checked match photos, as supplied (named by image id)",
                "reference-photos/   the photos of the shirt itself",
                "",
                "Verdicts and scores come from fixed rules applied to the findings; the findings come from an AI vision model",
                "(Claude) and should be checked by a person before being relied on."));

            Text("photos.csv", Csv(
                ["Image id", "File", "Game", "Date", "Caption", "Credit", "Player checked", "Verdict", "Score", "Examiner decision", "Decided by", "Decided at (UTC)", "Assessment"],
                comparisons.OrderBy(c => InvestigationRunner.EventLabel(c.Sighting!.SourceImage!)).ThenByDescending(c => c.Score).Select(c =>
                {
                    var img = c.Sighting!.SourceImage!;
                    return new[]
                    {
                        img.Id.ToString(), img.ExternalKey, img.EventName ?? "", img.EventDate?.ToString("yyyy-MM-dd") ?? "", img.Caption ?? "", img.Credit ?? "",
                        c.Sighting.PositionInFrame, c.Verdict.ToString(), c.Score.ToString(), c.Review.ToString(), c.ReviewedBy ?? "",
                        c.ReviewedUtc?.ToString("yyyy-MM-dd HH:mm") ?? "", c.Assessment,
                    };
                })));

            Text("findings.csv", Csv(
                ["Image id", "Feature", "Category", "Permanence", "Distinctiveness", "Result", "Certainty", "Weight", "Observation", "Box on match photo (thousandths x,y,w,h)"],
                comparisons.SelectMany(c => c.Findings.Where(f => f.Result != FindingResult.NotVisible && f.SameMarkAs is null).OrderByDescending(f => Math.Abs(f.Weight)).Select(f =>
                {
                    var feat = f.ShirtFeatureId is { } fid ? features.GetValueOrDefault(fid) : null;
                    return new[]
                    {
                        c.Sighting!.SourceImageId.ToString(), f.ShirtFeatureId is { } n ? $"#{n}" : "", feat?.Category.ToString() ?? "", feat?.Permanence.ToString() ?? "",
                        feat?.Distinctiveness.ToString() ?? "", f.Result.ToString(), f.Certainty, f.Weight.ToString("0.##"), FindingWording.Of(f), f.MatchBox ?? "",
                    };
                }))));

            Text("fingerprint.csv", Csv(
                ["Feature", "Category", "Permanence", "Distinctiveness", "Where", "What", "Verified by examiner", "Switched off", "Reference photo id", "Box on reference photo"],
                shirt.Features.Where(f => !f.Archived).OrderBy(f => f.Id).Select(f => new[]
                {
                    $"#{f.Id}", f.Category.ToString(), f.Permanence.ToString(), f.Distinctiveness.ToString(), f.Region, f.Description,
                    f.UserVerified ? "yes" : "", f.Disabled ? "yes" : "", f.RefImageId?.ToString() ?? "", f.RefBox ?? "",
                })));

            if (run.ReportJson is not null) Text("report.json", run.ReportJson);

            foreach (var img in comparisons.Select(c => c.Sighting!.SourceImage!).DistinctBy(i => i.Id))
                Photo($"match-photos/{img.Id}-{SafeName(Path.GetFileName(img.ExternalKey))}", img.FileId);
            foreach (var (img, n) in shirt.Images.OrderBy(i => i.View).ThenBy(i => i.Id).Select((img, n) => (img, n + 1)))
                Photo($"reference-photos/{n:00}-{img.View}-{img.Id}{Path.GetExtension(img.OriginalFileName)}", img.FileId);
        }

        return new ApiFileResponse("application/zip", Content: buffer.ToArray())
        {
            DownloadName = $"{SafeName(shirt.Title)} - evidence pack {id}.zip",
        };
    }

    /// <summary>A CSV file (Excel-friendly): every value quoted, quotes doubled, one line per row.</summary>
    internal static string Csv(string[] header, IEnumerable<string[]> rows)
    {
        static string Cell(string s) => "\"" + CsvText.NoFormula(s).Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
        return string.Join("\r\n", new[] { header }.Concat(rows).Select(r => string.Join(",", r.Select(Cell)))) + "\r\n";
    }

    private static string SafeName(string s)
    {
        var bad = Path.GetInvalidFileNameChars();
        var cleaned = new string(s.Select(ch => bad.Contains(ch) ? '_' : ch).ToArray()).Trim();
        return cleaned.Length == 0 ? "file" : cleaned.Length > 80 ? cleaned[..80] : cleaned;
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var run = await FindAsync(id);
        if (run is null) return ServiceError.NotFound();
        if (run.Status is not (RunStatus.Completed or RunStatus.Failed)) return ServiceError.BadRequest("Run is still in progress.");
        await db.DeleteRunsAsync(db.Runs.Where(r => r.Id == id));
        return ServiceResult.Success();
    }

    /// <summary>The run, if it belongs to one of the user's companies.</summary>
    private Task<InvestigationRun?> FindAsync(int id)
    {
        return db.Runs.FirstOrDefaultAsync(r => r.Id == id && r.CompanyId == currentCompany.Id);
    }
}
