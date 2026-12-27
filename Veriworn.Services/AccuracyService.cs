using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;
using Veriworn.Services.Models.Accuracy;

namespace Veriworn.Services;

public sealed class AccuracyService(VeriwornDbContext db, ICurrentCompany currentCompany) : IAccuracyService
{
    public async Task<ApiAccuracyResponse> GetAsync()
    {
        var cid = currentCompany.Id;
        var reviewed = await db.Comparisons.AsNoTracking()
            .Include(c => c.Findings)
            .Include(c => c.Sighting!).ThenInclude(s => s.SourceImage)
            .Include(c => c.Sighting!).ThenInclude(s => s.Run!).ThenInclude(r => r.Shirt)
            .Where(c => c.Review != ReviewStatus.Unreviewed && c.Sighting!.Run!.CompanyId == cid)
            .ToListAsync();

        // A review is copied with the comparison when a later run reuses it, so the same photo of the same player
        // can appear in several runs: count it once, from its latest run.
        var unique = reviewed
            .GroupBy(c => (c.Sighting!.Run!.ShirtId, c.Sighting.SourceImage!.ContentHash, c.Sighting.PositionInFrame))
            .Select(g => g.OrderByDescending(c => c.Sighting!.RunId).First())
            .ToList();

        // Re-score each one from its stored findings with today's rules: free, and shows whether a rule change helps.
        var shirtIds = unique.Select(c => c.Sighting!.Run!.ShirtId).Distinct().ToList();
        var features = await db.ShirtFeatures.AsNoTracking().Where(f => shirtIds.Contains(f.ShirtId)).ToDictionaryAsync(f => f.Id);
        foreach (var run in reviewed.GroupBy(c => c.Sighting!.RunId)) SameMarks.Link(run, features);
        MatchVerdict Today(Comparison c)
        {
            var scored = c.Findings.Where(f => f.SameMarkAs is null && f.ShirtFeatureId is { } id && features.ContainsKey(id))
                .Select(f => InvestigationRunner.ToScored(f, features[f.ShirtFeatureId!.Value])).ToList();
            return EvidenceScorer.Score(scored, c.SightingConfirmed,
                EvidenceScorer.SleeveLengthMismatch(c.ReferenceSleeveLength, c.ObservedSleeveLength),
                poppyMismatch: Poppies.Mismatch(c)).Verdict;
        }

        var graded = unique.Select(c =>
        {
            var today = Today(c);
            return (C: c, Today: today, Then: Accuracy.Grade(c.Verdict, c.Review)!.Value, Now: Accuracy.Grade(today, c.Review)!.Value);
        }).ToList();

        static ApiAccuracyTallyResponse Tally(IEnumerable<AccuracyOutcome> outcomes)
        {
            var list = outcomes.ToList();
            return new ApiAccuracyTallyResponse(
                list.Count(o => o == AccuracyOutcome.Agreed), list.Count(o => o == AccuracyOutcome.Cautious),
                list.Count(o => o == AccuracyOutcome.MissedMatch), list.Count(o => o == AccuracyOutcome.FalseMatch));
        }

        var disagreements = graded
            .Where(g => g.Then is AccuracyOutcome.MissedMatch or AccuracyOutcome.FalseMatch || g.Now is AccuracyOutcome.MissedMatch or AccuracyOutcome.FalseMatch)
            .OrderByDescending(g => g.C.ReviewedUtc ?? g.C.CreatedUtc)
            .Select(g => new ApiAccuracyCaseResponse(
                g.C.Sighting!.RunId, g.C.Id, g.C.Sighting.SourceImageId, g.C.Sighting.Run!.Shirt?.Title ?? $"Shirt {g.C.Sighting.Run.ShirtId}",
                InvestigationRunner.EventLabel(g.C.Sighting.SourceImage!), g.C.Verdict, g.Today, g.C.Review, g.Then, g.Now,
                g.C.ReviewedBy, g.C.ReviewedUtc))
            .ToList();

        return new ApiAccuracyResponse(
            graded.Count, graded.Count(g => g.C.Review == ReviewStatus.Confirmed), graded.Count(g => g.C.Review == ReviewStatus.Rejected),
            Tally(graded.Select(g => g.Then)), Tally(graded.Select(g => g.Now)), disagreements);
    }
}
