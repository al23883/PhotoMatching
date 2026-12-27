using System.Linq.Expressions;
using System.Text.Json;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Imaging;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;
using Veriworn.Services.Models.Runs;
using Veriworn.Services.Vision;

namespace Veriworn.Services.Helpers;

public static class RunMapper
{
    private static readonly JsonSerializerOptions CaseInsensitive = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Database projection for the reports list.</summary>
    public static readonly Expression<Func<InvestigationRun, ApiRunSummaryResponse>> ToSummary = r => new ApiRunSummaryResponse(
        r.Id, r.ShirtId, r.Shirt!.Title, r.LibraryId, r.Library!.Name,
        // The shirt's thumbnail: the photo picked as default, otherwise the first one (as on the shirts list).
        r.Shirt.Images.OrderByDescending(i => i.IsDefault).ThenBy(i => i.View).ThenBy(i => i.Id).Select(i => (int?)i.Id).FirstOrDefault(),
        Details(r.Shirt.Club, r.Shirt.Season, r.Shirt.KitType),
        r.Status, r.StatusMessage, r.CreatedUtc, r.FinishedUtc, r.TotalImages, r.CandidateCount, r.Economy, r.CostUsd,
        r.Sightings.Count(s => s.Comparison != null && (s.Comparison.Verdict == MatchVerdict.Match || s.Comparison.Verdict == MatchVerdict.ProbableMatch)), r.Model);

    /// <summary>"Leeds · 1974/75 · Home", without what isn't known. Put together here rather than by the database.</summary>
    private static string Details(params string?[] parts) => string.Join(" · ", parts.Where(p => !string.IsNullOrEmpty(p)));

    /// <summary>Database projection for the run page's reference photos.</summary>
    public static readonly Expression<Func<ShirtImage, ApiRunReferenceImageResponse>> ToReferenceImage = i => new ApiRunReferenceImageResponse(
        i.Id, i.View, i.IsDefault, i.OriginalFileName);

    public static ApiRunShirtResponse ToRunShirt(this Shirt s) => new(
        s.Id, s.Title, s.Club, s.Season, s.KitType, s.PlayerName, s.SquadNumber, s.NameOnBack, s.FingerprintSummary, s.Manufacturer, s.SleeveLength, s.IsCountry);

    public static ApiRunLibraryResponse ToRunLibrary(this ImageLibrary l) => new(l.Id, l.Name, l.Location);

    /// <summary>The shirt's landmark areas, when they were found on one of its photos.</summary>
    public static ApiShirtLandmarksResponse? ToShirtLandmarks(string? landmarksJson) =>
        LandmarkSet.Parse(landmarksJson) is { ImageId: { } imageId } set ? new(imageId, set.ToRegions()) : null;

    public static List<ApiLandmarkRegionResponse> ToRegions(this LandmarkSet set) =>
        set.Regions().Select(r => new ApiLandmarkRegionResponse(r.Key, r.Label, string.Join(",", r.Region))).ToList();

    /// <summary>A compared photo with its findings (strongest evidence first), each joined to the shirt feature it checked.</summary>
    public static ApiComparisonResponse ToResponse(this Comparison c, IReadOnlyDictionary<int, ShirtFeature> features)
    {
        var img = c.Sighting!.SourceImage!;
        return new ApiComparisonResponse(
            c.Id, c.Verdict, c.Score, c.ModelConfidence, PlainEnglish.Of(c.AngleAndConditions), PlainEnglish.Of(c.Assessment), PlainEnglish.Of(c.ScoringExplanation),
            c.Review, c.ReviewNote,
            JsonSerializer.Deserialize<List<AdditionalObservation>>(c.AdditionalObservationsJson, CaseInsensitive) ?? [],
            new ApiComparisonImageResponse(img.Id, img.ExternalKey, img.Caption, img.EventName, img.EventDate, img.Credit, InvestigationRunner.EventLabel(img)),
            new ApiComparisonSightingResponse(c.Sighting.PositionInFrame, c.Sighting.ViewAngle, c.Sighting.SquadNumber, c.Sighting.NameOnBack, c.Sighting.ContextClues,
                Boxes.Parse(c.Sighting.ShirtBox)),
            // Landmark areas on the match shirt, paired with the same areas on the reference shirt.
            LandmarkSet.Parse(c.Sighting.LandmarksJson)?.ToRegions(),
            c.Findings.Where(f => f.SameMarkAs is null).OrderByDescending(f => Math.Abs(f.Weight)).Select(f => f.ToResponse(features)).ToList(),
            c.ReviewedBy, c.ReviewedUtc, MissingMarks.Of(c));
    }

    public static ApiFindingResponse ToResponse(this FeatureFinding f, IReadOnlyDictionary<int, ShirtFeature> features)
    {
        features.TryGetValue(f.ShirtFeatureId ?? 0, out var feat);
        return new ApiFindingResponse(
            f.ShirtFeatureId, f.Result, f.Certainty, FindingWording.Of(f), f.Weight,
            feat?.Category, feat?.Permanence, feat?.Distinctiveness, feat?.Description, feat?.Region,
            Boxes.Parse(f.MatchBox), feat?.RefImageId, Boxes.Parse(feat?.RefBox), f.Rejected,
            feat is null ? null : FeatureAreas.Of(feat), FeatureAreas.AnswerOf(f), f.ExaminerAnswer,
            FindingWording.HiddenAiText(f), feat is not null && FeatureAreas.IsAlignment(feat), feat?.Mark);
    }

    /// <summary>A candidate sighting with its comparison, if it has been compared yet.</summary>
    public static ApiCandidateResponse ToCandidate(this Sighting s, Comparison? c)
    {
        var img = s.SourceImage!;
        return new ApiCandidateResponse(
            s.Id, new ApiCandidateImageResponse(img.Id, img.ExternalKey, InvestigationRunner.EventLabel(img)),
            s.PositionInFrame, s.ViewAngle, s.SquadNumber, s.NameOnBack,
            c is not null, c?.Verdict, c?.Score, c?.Id, s.Prescreen == "Unlikely");
    }
}
