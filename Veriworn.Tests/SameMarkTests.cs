using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Helpers;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;

namespace Veriworn.Tests;

/// <summary>One mark recorded as several details is shown and counted once.</summary>
public class SameMarkTests
{
    private static ShirtFeature Feature(int id, string? refBox, int? image = 1, FeatureArea area = FeatureArea.MudAndStains) =>
        new() { Id = id, Area = area, RefImageId = image, RefBox = refBox, Category = FeatureCategory.MudOrStain };

    private static FeatureFinding Found(int id, string? box, FindingResult result = FindingResult.Consistent, string certainty = "High", FeatureAnswer? answer = null) =>
        new() { ShirtFeatureId = id, MatchBox = box, Result = result, Certainty = certainty, ExaminerAnswer = answer };

    private static Comparison Photo(params FeatureFinding[] findings) => new()
    {
        Findings = [.. findings], SightingConfirmed = true,
        Sighting = new Sighting { SourceImage = new SourceImage { EventName = "Sunderland v Norwich" } },
    };

    private static Dictionary<int, ShirtFeature> Of(params ShirtFeature[] features) => features.ToDictionary(f => f.Id);

    // The real case: a smear, its lower end, and the whole patch seen in another photo of the shirt.
    private static Dictionary<int, ShirtFeature> Smear() => Of(Feature(881, "375,466,265,225"), Feature(882, "338,667,273,117"), Feature(883, "669,448,47,77", 2));
    private static Comparison Close() => Photo(Found(881, "681,471,60,130"), Found(882, "658,532,82,82", certainty: "Low"), Found(883, "628,457,164,164", certainty: "Medium"));

    [Fact]
    public void One_smear_recorded_three_times_counts_once_in_every_photo()
    {
        var features = Smear();
        // In the last photo the boxes hardly touch: the others say they are one mark.
        Comparison[] photos = [Close(), Photo(Found(881, "560,328,160,96", FindingResult.Inconsistent), Found(882, "560,392,140,56", FindingResult.Inconsistent), Found(883, "520,312,156,67", FindingResult.Inconsistent)), Photo(Found(881, "551,489,53,77", certainty: "Medium"), Found(883, "519,543,45,64", certainty: "Medium"))];
        InvestigationRunner.ApplyCurrentRules(photos, features);
        Assert.All(features.Values, f => Assert.Equal(881, f.Mark));
        Assert.Equal([1, 0, 1], photos.Select(p => p.Score));
        Assert.Equal([1, 0, 0], photos[0].Findings.Select(f => f.Weight));
        var shown = Assert.Single(photos[0].ToResponse(features).Findings);
        Assert.Equal((881, 881), (shown.ShirtFeatureId, shown.Mark));
    }

    [Fact]
    public void The_answered_finding_speaks_for_the_mark_whatever_the_answer()
    {
        var photo = Close();
        photo.Findings[2].ExaminerAnswer = FeatureAnswer.NoMatch;
        SameMarks.Link([photo], Smear());
        Assert.Equal([883, 883, null], photo.Findings.Select(f => f.SameMarkAs));
        photo.Findings[2].ExaminerAnswer = FeatureAnswer.Match;
        SameMarks.Link([photo], Smear());
        Assert.Equal([883, 883, null], photo.Findings.Select(f => f.SameMarkAs));
    }

    [Fact]
    public void A_mark_seen_under_different_details_counts_once_for_the_game()
    {
        var features = Of(Feature(1, "100,100,100,100", area: FeatureArea.RipsPullsAndHoles), Feature(2, "110,110,80,80", area: FeatureArea.RipsPullsAndHoles));
        Comparison[] photos = [Photo(Found(1, null)), Photo(Found(2, null))];
        InvestigationRunner.ApplyCurrentRules(photos, features);
        Assert.Equal(1, FeatureAreas.CountUnique(features.Values));
    }

    [Theory]
    [InlineData("100,100,100,100", "140,100,100,100", true)]   // more than half of it
    [InlineData("100,100,100,100", "150,100,100,100", false)]  // only half
    [InlineData("555,268,90,45", "600,245,125,205", false)]    // mud dots beside heavier staining (shirt 69)
    [InlineData("100,100,100,100", "300,100,100,100", false)]  // beside it
    [InlineData("100,100,100,100", "100,300,100,100", false)]  // below it
    [InlineData("100,100,20,20", "50,50,300,300", false)]      // a wide area, not the mark
    [InlineData(null, "100,100,100,100", false)]
    [InlineData("100,100,100,100", null, false)]
    public void Boxes_on_the_same_spot(string? a, string? b, bool same) => Assert.Equal(same, SameMarks.SameSpot(a, b));

    [Theory]
    [InlineData(FeatureArea.MudAndStains, FeatureArea.RipsPullsAndHoles)] // a tear in a stain is two marks
    [InlineData(FeatureArea.FabricPattern, FeatureArea.FabricPattern)]    // neighbouring pattern places are separate evidence
    public void Different_evidence_is_never_joined(FeatureArea a, FeatureArea b)
    {
        var features = Of(Feature(1, "100,100,100,100", area: a), Feature(2, "100,100,100,100", area: b));
        var photo = Photo(Found(1, "100,100,100,100"), Found(2, "100,100,100,100"));
        SameMarks.Link([photo], features);
        Assert.Equal([1, 2], features.Values.Select(f => f.Mark));
        Assert.All(photo.Findings, f => Assert.Null(f.SameMarkAs));
    }

    [Fact]
    public void Marks_apart_on_your_shirt_stay_apart_and_one_rough_box_is_not_enough()
    {
        var apart = Of(Feature(1, "100,100,50,50"), Feature(2, "300,100,50,50"));
        SameMarks.Link([Photo(Found(1, "100,100,90,90"), Found(2, "100,100,90,90"))], apart);
        Assert.Equal([1, 2], apart.Values.Select(f => f.Mark));

        // Nor does a wider detail on another photo that covers both.
        var covered = Of(Feature(1, "100,100,50,50"), Feature(2, "300,100,50,50"), Feature(3, "1,1,50,50", 2));
        SameMarks.Link([Photo(Found(1, "100,100,50,50"), Found(2, "150,100,50,50"), Found(3, "100,100,100,50"))], covered);
        Assert.Equal([1, 2, 1], covered.Values.Select(f => f.Mark));

        var unsure = Of(Feature(1, null), Feature(2, null));
        SameMarks.Link([Photo(Found(1, "100,100,90,90"), Found(2, "100,100,90,90")), Photo(Found(1, "100,100,90,90"), Found(2, "400,100,90,90"))], unsure);
        Assert.Equal([1, 2], unsure.Values.Select(f => f.Mark));
    }

    [Fact]
    public void Places_on_different_photos_of_the_shirt_are_not_compared()
    {
        var features = Of(Feature(1, "100,100,100,100"), Feature(2, "100,100,100,100", 2), Feature(3, "100,100,100,100", null), Feature(4, "100,100,100,100", null));
        SameMarks.Link([Photo(Found(1, null), Found(2, null), Found(3, null), Found(4, null))], features);
        Assert.Equal([1, 2, 3, 4], features.Values.Select(f => f.Mark));
    }
}
