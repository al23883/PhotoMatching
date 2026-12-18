using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Core.Vision;
using Wornprint.Data;
using Wornprint.Data.Services;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Comparisons;

namespace Wornprint.Services.Implementations;

public sealed class ComparisonService(WornprintDbContext db, ICurrentUser currentUser) : IComparisonService
{
    public async Task<ServiceResult> ReviewAsync(int id, ApiReviewRequest request)
    {
        var c = await db.Comparisons.Include(x => x.Findings).Include(x => x.Sighting!).ThenInclude(s => s.Run).FirstOrDefaultAsync(x => x.Id == id);
        if (c is null || !await db.IsMemberAsync(currentUser.Id, c.Sighting!.Run!.CompanyId)) return ServiceError.NotFound();
        c.Review = request.Review;
        // The photo's shown verdict follows the decision (a confirmed photo shows as a match).
        var features = await db.ShirtFeatures.AsNoTracking().Where(f => f.ShirtId == c.Sighting.Run.ShirtId).ToDictionaryAsync(f => f.Id);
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
        if (c is null || !await db.IsMemberAsync(currentUser.Id, c.Sighting!.Run!.CompanyId)) return ServiceError.NotFound();
        var finding = c.Findings.FirstOrDefault(f => f.ShirtFeatureId == featureId);
        if (finding is null) return ServiceError.NotFound();
        finding.Rejected = request.Rejected;
        finding.ExaminerAnswer = request.Rejected ? null : request.Answer;
        var features = await db.ShirtFeatures.AsNoTracking().Where(f => f.ShirtId == c.Sighting.Run.ShirtId).ToDictionaryAsync(f => f.Id);
        InvestigationRunner.Rescore(c, features);
        await db.SaveChangesAsync();
        return new ApiFindingReviewResponse(c.Verdict, c.Score, c.ScoringExplanation);
    }

    public async Task<ServiceResult<ApiFindingTextResponse>> SetFindingTextAsync(int id, int featureId, ApiFindingTextRequest request)
    {
        var c = await db.Comparisons.Include(x => x.Findings).Include(x => x.Sighting!).ThenInclude(s => s.Run).FirstOrDefaultAsync(x => x.Id == id);
        if (c is null || !await db.IsMemberAsync(currentUser.Id, c.Sighting!.Run!.CompanyId)) return ServiceError.NotFound();
        var finding = c.Findings.FirstOrDefault(f => f.ShirtFeatureId == featureId);
        var feature = await db.ShirtFeatures.FirstOrDefaultAsync(f => f.Id == featureId && f.ShirtId == c.Sighting.Run.ShirtId);
        if (finding is null || feature is null) return ServiceError.NotFound();
        if (request.Description is not null)
        {
            if (Text.Clean(request.Description, MaxText) is not { } description) return ServiceError.BadRequest("Say what the detail is.");
            feature.Description = description;
        }
        // Blank, or the AI's own words unchanged: the AI's text stands.
        var seen = Text.Clean(request.Observation, MaxText);
        finding.ExaminerObservation = seen == finding.Observation.Trim() ? null : seen;
        await db.SaveChangesAsync();
        return new ApiFindingTextResponse(feature.Description, finding.Wording, finding.ExaminerObservation is null ? null : finding.Observation);
    }

    /// <summary>The longest text kept for a detail.</summary>
    private const int MaxText = 1000;

    public async Task<ServiceResult> SetFindingBoxAsync(int id, int featureId, ApiFindingBoxRequest request)
    {
        var c = await db.Comparisons.Include(x => x.Findings).Include(x => x.Sighting!).ThenInclude(s => s.Run).FirstOrDefaultAsync(x => x.Id == id);
        if (c is null || !await db.IsMemberAsync(currentUser.Id, c.Sighting!.Run!.CompanyId)) return ServiceError.NotFound();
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
