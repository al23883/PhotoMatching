using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Helpers;
using Veriworn.Services.Imaging;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;
using Veriworn.Services.Models.Comparisons;
using Veriworn.Services.Storage;
using Veriworn.Services.Vision;

namespace Veriworn.Services;

public sealed class ComparisonService(VeriwornDbContext db, ICurrentUser currentUser, ICurrentCompany currentCompany, IClaudeKeys keys, IOptions<ClaudeOptions> options) : IComparisonService
{
    public async Task<ServiceResult> ReviewAsync(int id, ApiReviewRequest request)
    {
        var c = await db.Comparisons.Include(x => x.Findings).Include(x => x.Sighting!).ThenInclude(s => s.Run).FirstOrDefaultAsync(x => x.Id == id);
        if (c is null || c.Sighting!.Run!.CompanyId != currentCompany.Id) return ServiceError.NotFound();
        if (!Enum.IsDefined(request.Review)) return ServiceError.BadRequest("Choose a decision from the list.");
        c.Review = request.Review;
        // The photo's shown verdict follows the decision (a confirmed photo shows as a match).
        var features = await db.ShirtFeatures.AsNoTracking().Where(f => f.ShirtId == c.Sighting.Run.ShirtId).ToDictionaryAsync(f => f.Id);
        await LinkMarksAsync(c, features);
        InvestigationRunner.Rescore(c, features);
        c.ReviewNote = request.Note;
        // Who decided, and when: shown beside the decision and in the accuracy page.
        var me = await db.Users.AsNoTracking().Where(u => u.Id == currentUser.Id).Select(u => new { u.DisplayName, u.Email }).FirstOrDefaultAsync();
        c.ReviewedBy = c.Review == ReviewStatus.Unreviewed ? null : me is null ? currentUser.Id : string.IsNullOrWhiteSpace(me.DisplayName) ? me.Email : $"{me.DisplayName} ({me.Email})";
        c.ReviewedUtc = c.Review == ReviewStatus.Unreviewed ? null : DateTime.UtcNow;
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult<ApiFindingReviewResponse>> ReviewFindingAsync(int id, int featureId, ApiFindingReviewRequest request)
    {
        var c = await db.Comparisons.Include(x => x.Findings).Include(x => x.Sighting!).ThenInclude(s => s.Run).FirstOrDefaultAsync(x => x.Id == id);
        if (c is null || c.Sighting!.Run!.CompanyId != currentCompany.Id) return ServiceError.NotFound();
        var finding = c.Findings.FirstOrDefault(f => f.ShirtFeatureId == featureId);
        if (finding is null) return ServiceError.NotFound();
        // Words written before their answer was recorded belong to the answer being changed now.
        if (finding.ExaminerObservation is not null) finding.ExaminerObservationFor ??= FeatureAreas.AnswerOf(finding);
        finding.Rejected = request.Rejected;
        finding.ExaminerAnswer = request.Rejected ? null : request.Answer;
        var features = await db.ShirtFeatures.AsNoTracking().Where(f => f.ShirtId == c.Sighting.Run.ShirtId).ToDictionaryAsync(f => f.Id);
        await LinkMarksAsync(c, features);
        InvestigationRunner.Rescore(c, features);
        await db.SaveChangesAsync();
        return new ApiFindingReviewResponse(c.Verdict, c.Score, PlainEnglish.Of(c.ScoringExplanation), FindingWording.Of(finding), FindingWording.HiddenAiText(finding));
    }

    /// <summary>Which details are one mark is decided over every photo of the run, so the score here agrees with the results page.</summary>
    private async Task LinkMarksAsync(Comparison c, IReadOnlyDictionary<int, ShirtFeature> features)
    {
        var others = await db.Comparisons.AsNoTracking().Include(x => x.Findings)
            .Where(x => x.Sighting!.RunId == c.Sighting!.RunId && x.Id != c.Id).ToListAsync();
        SameMarks.Link([c, .. others], features);
    }

    public async Task<ServiceResult<ApiFindingTextResponse>> SetFindingTextAsync(int id, int featureId, ApiFindingTextRequest request)
    {
        var c = await db.Comparisons.Include(x => x.Findings).Include(x => x.Sighting!).ThenInclude(s => s.Run).FirstOrDefaultAsync(x => x.Id == id);
        if (c is null || c.Sighting!.Run!.CompanyId != currentCompany.Id) return ServiceError.NotFound();
        var finding = c.Findings.FirstOrDefault(f => f.ShirtFeatureId == featureId);
        var feature = await db.ShirtFeatures.FirstOrDefaultAsync(f => f.Id == featureId && f.ShirtId == c.Sighting.Run.ShirtId);
        if (finding is null || feature is null) return ServiceError.NotFound();
        if (request.Description is not null)
        {
            if (Text.Clean(request.Description, MaxText) is not { } description) return ServiceError.BadRequest("Say what the detail is.");
            feature.Description = description;
        }
        // Blank, or the standard text unchanged: the text goes on following the answer. Otherwise the words are kept
        // for the answer they were written for.
        var seen = Text.Clean(request.Observation, MaxText);
        finding.ExaminerObservation = seen == FindingWording.WithoutOwnWords(finding).Trim() ? null : seen;
        finding.ExaminerObservationFor = finding.ExaminerObservation is null ? null : FeatureAreas.AnswerOf(finding);
        await db.SaveChangesAsync();
        return new ApiFindingTextResponse(feature.Description, FindingWording.Of(finding), FindingWording.HiddenAiText(finding));
    }

    public async Task<ServiceResult<ApiFindingRewriteResponse>> RewriteFindingAsync(int id, int featureId, CancellationToken ct)
    {
        var c = await db.Comparisons.AsNoTracking().Include(x => x.Findings).Include(x => x.Sighting!).ThenInclude(s => s.Run)
            .Include(x => x.Sighting!).ThenInclude(s => s.SourceImage).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null || c.Sighting!.Run!.CompanyId != currentCompany.Id) return ServiceError.NotFound();
        var run = c.Sighting.Run;
        var finding = c.Findings.FirstOrDefault(f => f.ShirtFeatureId == featureId);
        var feature = await db.ShirtFeatures.AsNoTracking().FirstOrDefaultAsync(f => f.Id == featureId && f.ShirtId == run.ShirtId, ct);
        if (finding is null || feature is null) return ServiceError.NotFound();
        if (FeatureAreas.AnswerOf(finding) == FeatureAnswer.CantSee) return ServiceError.BadRequest("Choose Match, Partial match or No match first.");
        var shirtFile = await db.ShirtImages.Where(i => i.Id == feature.RefImageId).Select(i => (int?)i.FileId).FirstOrDefaultAsync(ct);
        if (shirtFile is not int shirtFileId || c.Sighting.SourceImage?.FileId is not int matchFileId)
            return ServiceError.BadRequest("This detail has no photo of both shirts to write from.");
        try
        {
            using var trace = AiTraceScope.Begin(new(CompanyId: run.CompanyId, ShirtId: run.ShirtId, RunId: run.Id,
                SourceImageId: c.Sighting.SourceImageId, SightingId: c.SightingId, ComparisonId: c.Id));
            var vision = (await keys.VisionForCompanyAsync(run.CompanyId, ct)).WithModel(options.Value.RewriteModel);
            var result = await vision.RequestAsync<FindingRewriteResult>("rewrite", Prompts.RewriteFinding,
                FindingRewriteRequest.Parts(finding, feature, shirtFileId, matchFileId, Boxes.Parse(c.Sighting.ShirtBox)),
                Schemas.RewriteFinding, options.Value.RewriteEffort, ct);
            // Counted in what the run has cost. Added in the database, so it can't overwrite anything else.
            await db.Runs.Where(r => r.Id == run.Id).ExecuteUpdateAsync(s => s
                .SetProperty(r => r.CostUsd, r => r.CostUsd + result.CostUsd)
                .SetProperty(r => r.InputTokens, r => r.InputTokens + result.InputTokens)
                .SetProperty(r => r.OutputTokens, r => r.OutputTokens + result.OutputTokens), CancellationToken.None);
            return Text.Clean(result.Value.Text, MaxText) is { } text
                ? new ApiFindingRewriteResponse(text, result.Value.Supported, result.CostUsd)
                : ServiceError.Problem("The AI sent back no text. Try again.");
        }
        catch (Exception ex) when (ex is InvalidOperationException or VisionRefusedException or VisionRequestException or StoredFileMissingException)
        {
            return ServiceError.Problem(ex.Message);
        }
        catch (JsonException) { return ServiceError.Problem("The AI's answer couldn't be read. Try again."); }
    }

    /// <summary>The longest text kept for a detail.</summary>
    private const int MaxText = 1000;

    public async Task<ServiceResult> SetFindingBoxAsync(int id, int featureId, ApiFindingBoxRequest request)
    {
        var c = await db.Comparisons.Include(x => x.Findings).Include(x => x.Sighting!).ThenInclude(s => s.Run).FirstOrDefaultAsync(x => x.Id == id);
        if (c is null || c.Sighting!.Run!.CompanyId != currentCompany.Id) return ServiceError.NotFound();
        if (Boxes.Format(request.Box) is not { } box) return ServiceError.BadRequest("The circle must be inside the photo.");
        if (request.Side == "match")
        {
            var finding = c.Findings.FirstOrDefault(f => f.ShirtFeatureId == featureId);
            if (finding is null) return ServiceError.NotFound();
            finding.MatchBox = box;
        }
        else if (request.Side == "shirt")
        {
            var feature = await db.ShirtFeatures.FirstOrDefaultAsync(f => f.Id == featureId && f.ShirtId == c.Sighting.Run.ShirtId);
            if (feature?.RefImageId is null) return ServiceError.NotFound();
            feature.RefBox = box;
        }
        else return ServiceError.BadRequest("Side must be match or shirt.");
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }
}
