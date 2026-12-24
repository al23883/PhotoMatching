using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Grading;
using Veriworn.Services.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;
using Veriworn.Services.Models.Grading;

namespace Veriworn.Services;

public sealed class GradingService(VeriwornDbContext db, ICurrentUser currentUser, ICurrentCompany currentCompany) : IGradingService
{
    private const int MaxListItems = 20;
    private const int MaxText = 500;
    // About a page of the report: a long one starts on page 1 and is printed in full on the evidence page.
    private const int MaxManualReason = 5000;
    internal const int MaxManualEvidence = 30;

    public static readonly JsonSerializerOptions AnswersJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<ServiceResult<ApiGradingResponse>> GetAsync(int shirtId)
    {
        var shirt = await MyShirtAsync(shirtId);
        if (shirt is null) return ServiceError.NotFound();
        var saved = await db.ShirtGradings.FirstOrDefaultAsync(g => g.ShirtId == shirtId);
        // A grade saved under the old 1 to 10★ scale reads as the nearest grade on the new one.
        var lastGrade = saved?.Grade is { } sg ? Grades.FromStored((int)sg) : null;
        var response = await BuildAsync(shirt, saved, Parse(saved?.AnswersJson), lastGrade);
        // The grade moves with the examiner's decisions on the results (photos confirmed or rejected, games excluded),
        // not only with saved answers: remember the latest one, so it stays shown while a later change needs review.
        if (saved is not null && response.Result.Grade is { } label && GradeFromLabel(label) is { } now
            && (now != saved.Grade || response.Result.NeedsReview != saved.NeedsReview))
        {
            saved.Grade = now;
            saved.NeedsReview = response.Result.NeedsReview;
            await db.SaveChangesAsync();
        }
        return response;
    }

    public async Task<ServiceResult<ApiGradingResponse>> SaveAsync(int shirtId, ApiGradingRequest request)
    {
        var shirt = await MyShirtAsync(shirtId, tracked: true);
        if (shirt is null) return ServiceError.NotFound();
        if (request.Answers is null) return ServiceError.BadRequest("The grading answers are missing.");
        if (request.RunId is { } rid && !await db.Runs.AnyAsync(r => r.Id == rid && r.ShirtId == shirtId && r.Status == RunStatus.Completed))
            return ServiceError.BadRequest("That run isn't a completed run of this shirt.");

        var answers = Clean(request.Answers);
        if (answers.ManualEvidence.FirstOrDefault(e => !WebLink.TryClean(e.Url, out _)) is { } badLink)
            return ServiceError.BadRequest(WebLink.NotAnAddress(badLink.Url));
        // Only photos added to this shirt's report.
        var photoIds = answers.ManualEvidence.Select(e => e.FileId).OfType<int>().Distinct().ToList();
        if (photoIds.Count > 0 && await db.StoredFiles.CountAsync(f => photoIds.Contains(f.Id) && f.ShirtId == shirtId && f.Kind == StoredFileKind.ReportEvidence) != photoIds.Count)
            return ServiceError.BadRequest("One of the photos isn't a photo of this shirt's report.");
        shirt.PatternVaries = request.PatternVaries;

        var grading = await db.ShirtGradings.FirstOrDefaultAsync(g => g.ShirtId == shirtId);
        // Entered with the documents (ShirtReportService.SetHologramAsync), so saving the grading never changes it.
        answers = answers with { HologramLocation = Parse(grading?.AnswersJson).HologramLocation };
        if (grading is null) db.ShirtGradings.Add(grading = new ShirtGrading { ShirtId = shirtId });
        grading.AnswersJson = JsonSerializer.Serialize(answers, AnswersJson);
        grading.RunId = request.RunId;
        grading.UpdatedUtc = DateTime.UtcNow;
        var me = await db.Users.AsNoTracking().Where(u => u.Id == currentUser.Id).Select(u => new { u.DisplayName, u.Email }).FirstOrDefaultAsync();
        grading.UpdatedBy = me is null ? currentUser.Id : string.IsNullOrWhiteSpace(me.DisplayName) ? me.Email : $"{me.DisplayName} ({me.Email})";

        var response = await BuildAsync(shirt, grading, answers, grading.Grade is { } gg ? Grades.FromStored((int)gg) : null);
        // Keep the last grade given while the shirt can't be graded for now (e.g. results waiting for review).
        if (response.Result.Grade is { } label) grading.Grade = GradeFromLabel(label);
        else if (response.Result.Missing.Count > 0 || response.Result.Passed == false || answers.IsManual) grading.Grade = null;
        grading.NeedsReview = response.Result.NeedsReview;
        await db.SaveChangesAsync();
        return response;
    }

    internal Task<Shirt?> MyShirtAsync(int id, bool tracked = false)
    {
        var q = db.Shirts.Where(s => s.Id == id && s.CompanyId == currentCompany.Id);
        return (tracked ? q : q.AsNoTracking()).FirstOrDefaultAsync();
    }

    /// <summary>Everything a grade (and its report) is worked out from, loaded once.</summary>
    internal sealed record GradingContext(
        Shirt Shirt, ShirtGrading? Saved, GradingAnswers Answers, List<ApiGradingRunResponse> Runs, InvestigationRun? Run,
        List<GameScore> Games, List<Comparison> Comparisons, Dictionary<int, ShirtFeature> Features, GradeOutcome Outcome);

    /// <summary>Loads the shirt's grading: its saved answers, the graded run's games under the photo-match rules, and the grade.</summary>
    internal async Task<GradingContext> LoadAsync(Shirt shirt, ShirtGrading? saved, GradingAnswers answers)
    {
        var runs = await db.Runs.AsNoTracking()
            .Where(r => r.ShirtId == shirt.Id && r.Status == RunStatus.Completed)
            .OrderByDescending(r => r.Id)
            .Select(r => new ApiGradingRunResponse(r.Id, r.CreatedUtc, r.Library!.Name))
            .ToListAsync();
        // Graded by hand: no results are used, even if a search was run before.
        var runId = answers.IsManual ? null : saved?.RunId is { } chosen && runs.Any(r => r.Id == chosen) ? chosen : runs.FirstOrDefault()?.Id;

        var features = await db.ShirtFeatures.AsNoTracking().Where(f => f.ShirtId == shirt.Id).ToDictionaryAsync(f => f.Id);
        var games = new List<GameScore>();
        var comparisons = new List<Comparison>();
        InvestigationRun? run = null;
        if (runId is { } id)
        {
            run = await db.Runs.AsNoTracking().Include(r => r.Library).FirstAsync(r => r.Id == id);
            var excluded = InvestigationRunner.ExcludedGames(run.ReportBuilderJson);
            comparisons = (await db.Comparisons.AsNoTracking()
                    .Include(c => c.Sighting!).ThenInclude(s => s.SourceImage)
                    .Include(c => c.Findings)
                    .Where(c => c.Sighting!.RunId == id).ToListAsync())
                .Where(c => !excluded.Contains(InvestigationRunner.EventLabel(c.Sighting!.SourceImage!))).ToList();
            InvestigationRunner.ApplyCurrentRules(comparisons, features);
            // The grade follows the examiner's decisions on the results page; the AI's readings are only suggestions.
            games = InvestigationRunner.ScoreGames(comparisons, features, shirt.PatternVaries, answers.Washed, humanDecisions: true)
                // The closest game first, as the results page ranks it: level, photos, then unique details matching.
                .OrderByDescending(g => g.Level).ThenByDescending(g => g.PhotosCombined).ThenByDescending(g => g.DistinctiveAgreements).ToList();
        }
        return new GradingContext(shirt, saved, answers, runs, run, games, comparisons, features, GradeEngine.Evaluate(answers, games));
    }

    /// <summary>The player as the report and its sentences name them: the full name, spelled as on the shirt.</summary>
    internal static string? PlayerOf(Shirt s) => s.PlayerName ?? s.NameOnBack;

    private async Task<ApiGradingResponse> BuildAsync(Shirt shirt, ShirtGrading? saved, GradingAnswers answers, Grade? lastGrade)
    {
        var ctx = await LoadAsync(shirt, saved, answers);
        var outcome = ctx.Outcome;
        // Grading uses a completed run's results: while a newer run is still going, the grade waits for it.
        var gradedRunId = ctx.Run?.Id ?? 0;
        var pendingRunId = answers.IsManual ? null : await db.Runs.Where(r => r.ShirtId == shirt.Id && r.Id > gradedRunId
            && r.Status != RunStatus.Completed && r.Status != RunStatus.Failed).MaxAsync(r => (int?)r.Id);
        var latest = outcome.Grade ?? (outcome.Missing.Count > 0 || outcome.Manual ? null : lastGrade);
        string NameOf(Grade x) => outcome.Manual ? Grades.ManualName : Grades.Name(x);
        var result = new ApiGradeResultResponse(
            outcome.Grade is { } g ? Grades.Label(g) : null,
            outcome.Grade is { } n ? NameOf(n) : null,
            outcome.Passed,
            outcome.Manual ? "No, graded by hand" : GradeWording.PhotoMatchLabel(outcome.PhotoMatch, outcome.MatchedGame?.PhotosCombined, outcome.MatchedGame is null ? 0 : 1 + (outcome.AlsoMatched?.Count ?? 0)),
            outcome.MatchedGame?.Game,
            answers.Service == ReportService.QuickOpinion ? GradingReportBuilder.QuickOpinionSentence(answers, shirt)
                : GradeWording.Summary(outcome, answers, PlayerOf(shirt), shirt.Season),
            outcome.NeedsReview,
            [.. outcome.Missing], [.. outcome.ReviewReasons], [.. outcome.Caps], [.. outcome.Steps],
            pendingRunId is not null, latest is { } l ? Grades.Label(l) : null, latest is { } ln ? NameOf(ln) : null,
            [.. new[] { outcome.MatchedGame }.Concat(outcome.AlsoMatched ?? []).OfType<GameScore>()
                .Select((x, k) => new ApiMatchedGameResponse(x.EventName ?? x.Game, x.PhotosCombined, k == 0))]);

        return new ApiGradingResponse(shirt.Id, answers, saved?.RunId, ctx.Run?.Id, shirt.PatternVaries, ctx.Runs, ctx.Games, result,
            saved?.UpdatedUtc, saved?.UpdatedBy, pendingRunId);
    }

    public static GradingAnswers Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new GradingAnswers();
        try { return JsonSerializer.Deserialize<GradingAnswers>(json, AnswersJson) ?? new GradingAnswers(); }
        catch (JsonException) { return new GradingAnswers(); }
    }

    private static Grade? GradeFromLabel(string label) => Grades.FromLabel(label);

    /// <summary>Trims free-text answers and drops empty ones, so a blank line never counts as an alteration or inconsistency.</summary>
    private static GradingAnswers Clean(GradingAnswers a)
    {
        static List<string> Lines(IEnumerable<string>? xs) => (xs ?? [])
            .Select(x => Text.Clean(x, MaxText)).Where(x => x is not null).Select(x => x!).Distinct().Take(MaxListItems).ToList();
        return a with
        {
            PreChecks = (a.PreChecks ?? []).Where(p => Enum.IsDefined(p.Key) && Enum.IsDefined(p.Value)).ToDictionary(p => p.Key, p => p.Value),
            ProvenanceDocuments = (a.ProvenanceDocuments ?? []).Where(Enum.IsDefined).Distinct().ToList(),
            NoProvenanceDocuments = a.NoProvenanceDocuments && (a.ProvenanceDocuments ?? []).Count == 0,
            ProvenanceGame = Text.Clean(a.ProvenanceGame, 200),
            ProvenanceNotes = Text.Clean(a.ProvenanceNotes, 4000),
            Alterations = Lines(a.Alterations),
            Inconsistencies = Lines(a.Inconsistencies),
            // "Game not known" clears the declared game and its date.
            DeclaredGame = a.GameKnown == false ? null : Text.Clean(a.DeclaredGame, 300),
            DeclaredGameDate = a.GameKnown != false && DateOnly.TryParseExact(a.DeclaredGameDate, "yyyy-MM-dd", out var gameDate) ? gameDate.ToString("yyyy-MM-dd") : null,
            ManualGrade = !a.ManualFailed && a.ManualGrade is { } mg && Enum.IsDefined(mg) ? mg : null,
            ManualReason = Text.Clean(a.ManualReason, MaxManualReason),
            // Each row is a photo or a link, never both; empty rows are dropped. Links are checked when saving.
            ManualEvidence = (a.ManualEvidence ?? []).Where(e => e is not null)
                .Select(e => new ManualEvidence(e.FileId, e.FileId is null && WebLink.TryClean(e.Url, out var url) ? url : e.FileId is null ? e.Url : null, Text.Clean(e.Caption, 200)))
                .Where(e => e.FileId is not null || e.Url is not null).Take(MaxManualEvidence).ToList(),
            Size = Text.Clean(a.Size, 20),
            Competition = Text.Clean(a.Competition, 100),
            Service = Enum.IsDefined(a.Service) ? a.Service : ReportService.Full,
            // A signature-only check is always a signature check.
            SignatureAddOn = a.Signed == true && (a.SignatureAddOn || a.Service == ReportService.SignatureOnly),
            SignatureResult = a.Signed == true && (a.SignatureAddOn || a.Service == ReportService.SignatureOnly) && a.SignatureResult is { } sr && SignatureCheck.IsDecision(sr) ? sr : null,
            SignatureAuthenticator = a.Signed == true && (a.SignatureAddOn || a.Service == ReportService.SignatureOnly) ? Text.Clean(a.SignatureAuthenticator, 200) : null,
            QuickOpinion = a.QuickOpinion is { } q && Enum.IsDefined(q) ? q : null,
            QuickOpinionConcerns = Lines(a.QuickOpinionConcerns),
            // Inspection rows: the check and its result are needed; blank rows are dropped.
            Inspection = (a.Inspection ?? [])
                .Select(r => r is null ? null : new InspectionCheck(Text.Clean(r.Check, 80) ?? "", Text.Clean(r.Result, 40) ?? "", Text.Clean(r.Found, MaxText), r.Ok))
                .Where(r => r is { Check.Length: > 0, Result.Length: > 0 }).Select(r => r!).Take(MaxListItems).ToList(),
        };
    }
}
