using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Imaging;
using Veriworn.Services.Investigations;
using Veriworn.Services.Vision;

namespace Veriworn.Tests;

/// <summary>Where comparison circles land: crops cut exactly to their box, close-up boxes mapped back, off-shirt boxes dropped.</summary>
public class CoordinateAccuracyTests
{
    [Fact]
    public void A_crop_covers_exactly_the_box_with_both_edges_rounded()
    {
        // 1333 px wide: 300/1000 = 399.9 px and 450/1000 = 599.85 px. Truncating the left edge and the width
        // separately gave 399..598, a pixel short on both ends; rounding each edge gives 400..600.
        var r = ImageLoader.PixelRect([300, 100, 150, 200], 1333, 1000);
        Assert.Equal((400, 100, 600, 300), (r.Left, r.Top, r.Right, r.Bottom));
    }

    [Fact]
    public void A_crop_stays_inside_the_image_and_is_at_least_16_pixels()
    {
        var edge = ImageLoader.PixelRect([995, 0, 5, 1000], 800, 600);
        Assert.Equal((784, 800), (edge.Left, edge.Right));   // grown leftwards at the far edge
        Assert.Equal((0, 600), (edge.Top, edge.Bottom));

        var tiny = ImageLoader.PixelRect([100, 100, 1, 1], 1000, 1000);
        Assert.Equal((100, 116), (tiny.Left, tiny.Right));

        var small = ImageLoader.PixelRect([0, 0, 1000, 1000], 10, 12);   // smaller than 16 px: the whole image
        Assert.Equal((0, 0, 10, 12), (small.Left, small.Top, small.Right, small.Bottom));
    }

    [Fact]
    public void A_close_up_box_maps_back_with_rounded_edges()
    {
        // Close-up 333 wide from 100: box 0..500 of it is 100..266.5 -> 100..267 (truncating gave width 166).
        Assert.Equal([100, 0, 167, 333], InvestigationRunner.ToPhotoBox([0, 0, 500, 1000], [100, 0, 333, 333]));
    }

    [Fact]
    public void Located_landmarks_answered_in_pixels_are_all_dropped()
    {
        int[] closeUp = [300, 200, 300, 500];
        // A 1400 px close-up answered in pixels: the sponsor is out of range, the logo and crest only look in range.
        var pixels = new LocateResult([400, 300, 80, 60], [700, 300, 90, 90], [380, 600, 700, 140]);
        Assert.Null(InvestigationRunner.LocatedLandmarks(pixels, closeUp, null));

        var thousandths = new LocateResult([250, 250, 100, 60], [600, 240, 110, 90], [260, 420, 480, 120]);
        var lm = InvestigationRunner.LocatedLandmarks(thousandths, closeUp, null);
        Assert.NotNull(lm);
        Assert.Equal("375,325,30,30", lm!.Logo);
    }

    [Fact]
    public void A_feature_box_off_the_players_shirt_is_dropped_but_the_finding_kept()
    {
        var on = Feature(1); var off = Feature(2);
        var features = new Dictionary<int, ShirtFeature> { [1] = on, [2] = off };
        var result = new CompareResult("Yes", "Short", "Short", "", [
            new(1, "Consistent", "High", "seen", [450, 300, 40, 40]),
            new(2, "Consistent", "High", "seen", [850, 700, 40, 40]),   // another player, far right
        ], [], "", "High");
        int[] shirtBox = [400, 200, 200, 400];

        var c = InvestigationRunner.BuildComparison(1, result, features, shirtBox: shirtBox);
        Assert.Equal("450,300,40,40", c.Findings.Single(f => f.ShirtFeatureId == 1).MatchBox);
        var dropped = c.Findings.Single(f => f.ShirtFeatureId == 2);
        Assert.Null(dropped.MatchBox);
        Assert.Equal(FindingResult.Consistent, dropped.Result);

        // Without a shirt box nothing is dropped.
        var unchecked_ = InvestigationRunner.BuildComparison(1, result, features);
        Assert.Equal("850,700,40,40", unchecked_.Findings.Single(f => f.ShirtFeatureId == 2).MatchBox);
    }

    [Fact]
    public void A_box_just_outside_the_shirt_box_is_kept()
    {
        // The scan's shirt box is approximate: a quarter of its size either side still counts.
        Assert.True(Boxes.CentreNear([590, 300, 40, 40], [400, 200, 200, 400]));
        Assert.False(Boxes.CentreNear([660, 300, 40, 40], [400, 200, 200, 400]));
    }

    private static ShirtFeature Feature(int id) => new()
    {
        Id = id, Category = FeatureCategory.Crease, Permanence = Permanence.Permanent, Distinctiveness = 5,
        Description = "d", Region = "r", BestViews = "Front",
    };
}
