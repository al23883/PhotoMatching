using System.Text.Json;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;
using Wornprint.Data;
using Wornprint.Data.Services;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Mapping;
using Wornprint.Services.Models.Runs;

namespace Wornprint.Services.Implementations;

public sealed class RunService(
    WornprintDbContext db,
    InvestigationRunner runner,
    Channel<int> queue,
    ICurrentUser currentUser) : IRunService
{
    private const int MaxBuilderChars = 5_000_000;
    private static readonly MatchVerdict[] VerdictOrder = [MatchVerdict.Match, MatchVerdict.ProbableMatch, MatchVerdict.Inconclusive, MatchVerdict.NotMatch];

    public async Task<List<ApiRunSummaryResponse>> ListAsync()
    {
        var cid = await db.CurrentCompanyIdAsync(currentUser.Id);
        return await db.Runs.Where(r => r.CompanyId == cid).OrderByDescending(r => r.Id).Take(100).Select(RunMapper.ToSummary).ToListAsync();
    }

    public async Task<ServiceResult<ApiIdResponse>> CreateAsync(ApiCreateRunRequest request)
    {
        var uid = currentUser.Id;
        // The shirt and the library must both belong to one of the user's companies, and to the same one.
        var shirtCompany = await db.Shirts.Where(s => s.Id == request.ShirtId && db.MyCompanyIds(uid).Contains(s.CompanyId))
            .Select(s => (int?)s.CompanyId).FirstOrDefaultAsync();
        if (shirtCompany is not int cid) return ServiceError.BadRequest("Unknown shirt.");
        if (!await db.Libraries.AnyAsync(l => l.Id == request.LibraryId && l.CompanyId == cid))
            return ServiceError.BadRequest("Unknown library. The shirt and the photo library must belong to the same company.");
        if (!await db.ShirtImages.AnyAsync(i => i.ShirtId == request.ShirtId)) return ServiceError.BadRequest("Upload reference photos of the shirt first.");
        var run = new InvestigationRun
        {
            ShirtId = request.ShirtId, LibraryId = request.LibraryId, Economy = request.Economy,
            OwnerId = uid, CompanyId = cid, StatusMessage = "Waiting to start...",
        };
        db.Runs.Add(run);
        await db.SaveChangesAsync();
        await queue.Writer.WriteAsync(run.Id);
        return new ApiIdResponse(run.Id);
    }

    public async Task<ServiceResult<ApiRunDetailResponse>> GetAsync(int id)
    {
        var uid = currentUser.Id;
        var run = await db.Runs.Include(r => r.Shirt).Include(r => r.Library).AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id && db.MyCompanyIds(uid).Contains(r.CompanyId));
        if (run is null) return ServiceError.NotFound();

        var features = await db.ShirtFeatures.Where(f => f.ShirtId == run.ShirtId).AsNoTracking().ToDictionaryAsync(f => f.Id);
        var comparisons = await db.Comparisons
            .Include(c => c.Sighting!).ThenInclude(s => s.SourceImage)
            .Include(c => c.Findings)
            .Where(c => c.Sighting!.RunId == id).AsNoTracking().ToListAsync();

        var items = comparisons
            .OrderBy(c => Array.IndexOf(VerdictOrder, c.Verdict)).ThenByDescending(c => c.Score)
            .Select(c => c.ToResponse(features))
            .ToList();

        // Each game's combined verdict: its photos' evidence pooled detail by detail (see GameScorer).
        var games = comparisons
            .GroupBy(c => InvestigationRunner.EventLabel(c.Sighting!.SourceImage!))
            .Select(g => GameScorer.Score(g.Key, g.Select(c => new GamePhoto(c.Id, c.Verdict, c.Review,
                c.Findings.Where(f => f.ShirtFeatureId is int fid && features.ContainsKey(fid))
                    .Select(f => new ScoredFinding(features[f.ShirtFeatureId!.Value], f.Result, f.Certainty, f.Observation)).ToList())).ToList()))
            .ToList();

        // A light candidate list so the run page can show sightings being processed live (compared ones with
        // their verdict, the rest still pending) while a run is comparing.
        var compBySighting = comparisons.ToDictionary(c => c.Sighting!.Id);
        var candidates = (await db.Sightings.Include(s => s.SourceImage)
                .Where(s => s.RunId == id && s.IsCandidate).AsNoTracking().ToListAsync())
            .Select(s => s.ToCandidate(compBySighting.GetValueOrDefault(s.Id)))
            .OrderByDescending(x => x.Compared).ThenByDescending(x => x.Score)
            .ToList();

        var referenceImages = await db.ShirtImages.Where(i => i.ShirtId == run.ShirtId).OrderBy(i => i.View).ThenBy(i => i.Id)
            .Select(RunMapper.ToReferenceImage).ToListAsync();

        return new ApiRunDetailResponse(
            run.Id, run.CompanyId, run.Status, run.StatusMessage, run.Error, run.CreatedUtc, run.StartedUtc, run.FinishedUtc,
            run.TotalImages, run.ScannedImages, run.CandidateCount, run.ComparedCount, run.InputTokens, run.OutputTokens,
            run.ReusedScans, run.ReusedComparisons, run.Economy, run.PrescreenedOut, run.CostUsd, run.FailedScans,
            run.Shirt!.ToRunShirt(),
            RunMapper.ToShirtLandmarks(run.Shirt!.LandmarksJson),
            run.Library!.ToRunLibrary(),
            features.Values.Count(f => !f.Archived && !f.Disabled),
            referenceImages,
            run.ReportJson is null ? null : JsonSerializer.Deserialize<ReportResult>(run.ReportJson),
            items,
            games,
            candidates);
    }

    public async Task<ServiceResult<string>> GetBuilderAsync(int id)
    {
        var uid = currentUser.Id;
        var run = await db.Runs.AsNoTracking().Where(r => r.Id == id && db.MyCompanyIds(uid).Contains(r.CompanyId))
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
        var uid = currentUser.Id;
        var run = await db.Runs.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id && db.MyCompanyIds(uid).Contains(r.CompanyId), ct);
        if (run is null) return ServiceError.NotFound();
        if (run.Status != RunStatus.Completed) return ServiceError.BadRequest("Only a finished report can be rewritten.");
        var before = run.CostUsd;
        await runner.RewriteReportAsync(id, ct);
        var after = await db.Runs.AsNoTracking().Where(r => r.Id == id).Select(r => r.CostUsd).FirstAsync(ct);
        return new ApiRewriteReportResponse(after - before);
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
        var uid = currentUser.Id;
        return db.Runs.FirstOrDefaultAsync(r => r.Id == id && db.MyCompanyIds(uid).Contains(r.CompanyId));
    }
}
