using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Imaging;
using Veriworn.Services.Investigations;
using Veriworn.Services.Vision;

namespace Veriworn.Tests;

/// <summary>Lining the reference shirt up with the match shirt from the logo, crest and sponsor.</summary>
public class AlignmentTests
{
    // Reference photo: portrait (3:4). Landmarks as a front shot would have them.
    private const double RefAspect = 0.75;
    private static readonly int[] RefLogo = [300, 300, 60, 50], RefCrest = [600, 290, 70, 70], RefSponsor = [320, 420, 360, 90];
    private static LandmarkSet Ref => new(1, Boxes.Format(RefLogo), Boxes.Format(RefCrest), Boxes.Format(RefSponsor));

    /// <summary>
    /// A known move of the shirt into a landscape match photo: scale, rotate and shift, done in square units
    /// (thousandths of height on both axes), then back to each photo's thousandths.
    /// </summary>
    private const double MatchAspect = 1.5;
    private static (double X, double Y) Move(double x, double y)
    {
        double sx = x * RefAspect, sy = y;                       // reference thousandths -> square
        double s = 0.45, th = 8 * Math.PI / 180;
        double u = s * (Math.Cos(th) * sx - Math.Sin(th) * sy) + 700, v = s * (Math.Sin(th) * sx + Math.Cos(th) * sy) + 150;
        return (u / MatchAspect, v);                              // square -> match thousandths
    }
    private static int[] MoveBox(int[] b)
    {
        var pts = new[] { Move(b[0], b[1]), Move(b[0] + b[2], b[1]), Move(b[0], b[1] + b[3]), Move(b[0] + b[2], b[1] + b[3]) };
        double x0 = pts.Min(p => p.X), x1 = pts.Max(p => p.X), y0 = pts.Min(p => p.Y), y1 = pts.Max(p => p.Y);
        return [(int)Math.Round(x0), (int)Math.Round(y0), (int)Math.Round(x1 - x0), (int)Math.Round(y1 - y0)];
    }
    private static LandmarkSet Match(int[]? logo = null, int[]? crest = null, int[]? sponsor = null) =>
        new(null, Boxes.Format(logo ?? MoveBox(RefLogo)), Boxes.Format(crest ?? MoveBox(RefCrest)), Boxes.Format(sponsor ?? MoveBox(RefSponsor)));

    [Fact]
    public void A_feature_lands_where_the_known_move_puts_it()
    {
        var fit = ShirtAlignment.Fit(Ref, Match(), RefAspect, MatchAspect);
        Assert.NotNull(fit);
        int[] feature = [450, 520, 40, 40];                       // below the sponsor
        var predicted = fit!.Predict(feature, margin: 0, minMargin: 0)!;
        var expected = Move(470, 540);                            // the feature's centre, moved
        Assert.InRange(predicted[0] + predicted[2] / 2.0, expected.X - 8, expected.X + 8);
        Assert.InRange(predicted[1] + predicted[3] / 2.0, expected.Y - 8, expected.Y + 8);
    }

    [Fact]
    public void The_predicted_spot_has_a_margin_round_it()
    {
        var fit = ShirtAlignment.Fit(Ref, Match(), RefAspect, MatchAspect)!;
        var tight = fit.Predict([450, 520, 40, 40], margin: 0, minMargin: 0)!;
        var loose = fit.Predict([450, 520, 40, 40], margin: 0.6, minMargin: 25)!;
        Assert.True(loose[0] < tight[0] && loose[1] < tight[1]);
        Assert.True(loose[2] > tight[2] && loose[3] > tight[3]);
    }

    [Fact]
    public void Sponsor_alone_is_a_line_and_cannot_fix_the_fit()
    {
        var onlySponsor = new LandmarkSet(null, null, null, Boxes.Format(MoveBox(RefSponsor)));
        Assert.Null(ShirtAlignment.Fit(Ref, onlySponsor, RefAspect, MatchAspect));
    }

    [Fact]
    public void A_mirror_image_is_refused()
    {
        // Every landmark reflected left to right (logo and crest swap sides): only a mirrored shirt fits that.
        int[] Flip(int[] b) => [1000 - b[0] - b[2], b[1], b[2], b[3]];
        var flipped = new LandmarkSet(null, Boxes.Format(Flip(RefLogo)), Boxes.Format(Flip(RefCrest)), Boxes.Format(Flip(RefSponsor)));
        Assert.Null(ShirtAlignment.Fit(Ref, flipped, RefAspect, RefAspect));
    }

    [Fact]
    public void A_misplaced_landmark_is_refused_rather_than_trusted()
    {
        // The scan boxed the "crest" on the shorts: the points no longer agree on one move.
        var wrong = Match(crest: [Math.Max(0, MoveBox(RefCrest)[0] - 150), 800, MoveBox(RefCrest)[2], MoveBox(RefCrest)[3]]);
        Assert.Null(ShirtAlignment.Fit(Ref, wrong, RefAspect, MatchAspect));
    }

    [Fact]
    public void A_spot_outside_the_players_shirt_is_not_cropped()
    {
        var fit = ShirtAlignment.Fit(Ref, Match(), RefAspect, MatchAspect)!;
        int[] shirt = [500, 100, 120, 200];                       // a shirt box far from where the feature lands
        Assert.Null(fit.Predict([450, 520, 40, 40], shirt));
    }

    [Fact]
    public void Plan_uses_features_on_the_landmark_photo_most_distinctive_first()
    {
        var shirt = new Shirt
        {
            LandmarksJson = Ref.ToJson(),
            Images = [new ShirtImage { Id = 1, FileId = 101 }, new ShirtImage { Id = 2, FileId = 102 }],
        };
        var feats = new List<ShirtFeature>
        {
            new() { Id = 10, RefImageId = 1, RefBox = "450,520,40,40", Distinctiveness = 3, Permanence = Permanence.Permanent, Category = FeatureCategory.Crease },
            new() { Id = 11, RefImageId = 1, RefBox = "350,480,40,40", Distinctiveness = 5, Permanence = Permanence.Permanent, Category = FeatureCategory.PatternAlignment },
            new() { Id = 12, RefImageId = 2, RefBox = "450,300,80,80", Distinctiveness = 5, Permanence = Permanence.Permanent, Category = FeatureCategory.NamePlacement },
            new() { Id = 13, RefImageId = 1, RefBox = null, Distinctiveness = 5, Permanence = Permanence.Permanent, Category = FeatureCategory.Other },
        };
        var plan = InvestigationRunner.PlanAlignment(shirt, feats, 10, _ => RefAspect)!;
        Assert.Equal([11, 10], plan.Features.Select(f => f.Feature.Id));   // back-photo and unlocated features can't be mapped
        Assert.True(plan.Features[0].Enhanced);                             // pattern feature: shown pattern-enhanced
        Assert.False(plan.Features[1].Enhanced);                            // crease: natural colour (enhancing removes folds)
        Assert.Null(InvestigationRunner.PlanAlignment(shirt, feats, 10, _ => null));   // photo unreadable: no plan
    }

    [Fact]
    public void A_sighting_without_landmarks_gets_no_aligned_close_ups()
    {
        var shirt = new Shirt { LandmarksJson = Ref.ToJson(), Images = [new ShirtImage { Id = 1, FileId = 101 }] };
        var plan = InvestigationRunner.PlanAlignment(shirt,
            [new ShirtFeature { Id = 1, RefImageId = 1, RefBox = "450,520,40,40", Distinctiveness = 4, Permanence = Permanence.Permanent }], 10, _ => RefAspect);
        Assert.Empty(InvestigationRunner.AlignSighting(plan, new Sighting { LandmarksJson = null }, MatchAspect));
        var withLandmarks = new Sighting { LandmarksJson = Match().ToJson() };
        Assert.Single(InvestigationRunner.AlignSighting(plan, withLandmarks, MatchAspect));
    }

    [Theory]
    [InlineData(new[] { 100, 800, 40, 40 }, true)]   // the AI put it away from the spot
    [InlineData(new[] { 300, 200, 500, 500 }, true)] // far bigger than the spot
    [InlineData(new int[0], true)]                   // the AI gave no box
    [InlineData(null, false)]                        // on the spot: the AI's own box is kept
    public void A_circle_away_from_the_lined_up_spot_is_put_on_it(int[]? given, bool moved)
    {
        var feature = new ShirtFeature { Id = 1, RefImageId = 1, RefBox = "450,520,40,40", Distinctiveness = 4, Permanence = Permanence.Permanent, BestViews = "Front", Description = "d", Region = "r" };
        var shirt = new Shirt { LandmarksJson = Ref.ToJson(), Images = [new ShirtImage { Id = 1, FileId = 101 }] };
        var plan = InvestigationRunner.PlanAlignment(shirt, [feature], 10, _ => RefAspect);
        var aligned = InvestigationRunner.AlignSighting(plan, new Sighting { LandmarksJson = Match().ToJson() }, MatchAspect);
        var spot = aligned.Single().Spot!;
        given ??= [spot[0] + 2, spot[1] + 2, spot[2], spot[3] - 2];

        var c = InvestigationRunner.BuildComparison(1, new CompareResult("Yes", "Short", "Short", "", [new(1, "Consistent", "High", "seen", [.. given])], [], "", "High"),
            new Dictionary<int, ShirtFeature> { [1] = feature }, aligned: aligned);
        Assert.Equal(string.Join(",", moved ? spot : given), c.Findings.Single().MatchBox);

        // Not visible in the photo: no circle at all.
        var hidden = InvestigationRunner.BuildComparison(1, new CompareResult("Yes", "Short", "Short", "", [new(1, "NotVisible", "High", "hidden", [])], [], "", "High"),
            new Dictionary<int, ShirtFeature> { [1] = feature }, aligned: aligned);
        Assert.Null(hidden.Findings.Single().MatchBox);
    }

    [Fact]
    public void A_logo_boxed_far_too_wide_is_left_out_of_the_fit()
    {
        // A real answer: the logo was boxed nearly three times its width, which pulled every circle sideways.
        var logo = MoveBox(RefLogo);
        var fit = ShirtAlignment.Fit(Ref, Match(logo: [logo[0], logo[1], logo[2] * 3, logo[3]]), RefAspect, MatchAspect);
        var clean = ShirtAlignment.Fit(Ref, Match(), RefAspect, MatchAspect);
        var (a, b) = (fit!.Predict([450, 520, 40, 40], margin: 0, minMargin: 0)!, clean!.Predict([450, 520, 40, 40], margin: 0, minMargin: 0)!);
        Assert.InRange(a[0], b[0] - 4, b[0] + 4);
        Assert.InRange(a[1], b[1] - 8, b[1] + 8);
    }

    [Fact]
    public void The_closer_look_takes_in_everything_found_with_room_round_it()
    {
        Assert.Equal([200, 200, 600, 200], InvestigationRunner.CloserLook(new LandmarkSet(null, "350,250,40,30", "600,250,50,40", "350,300,300,50")));
        Assert.Null(InvestigationRunner.CloserLook(new LandmarkSet(null, "100,100,100,100", null, "100,700,800,200")));   // already most of the photo
    }

    [Fact]
    public void Landmarks_are_only_looked_for_when_they_can_help()
    {
        var shirt = new Shirt { LandmarksJson = Ref.ToJson(), Images = [new ShirtImage { Id = 1, FileId = 101 }] };
        var plan = InvestigationRunner.PlanAlignment(shirt, [new ShirtFeature { Id = 1, RefImageId = 1, RefBox = "450,520,40,40" }], 10, _ => RefAspect);
        Assert.True(InvestigationRunner.NeedsLandmarks(plan, new Sighting { ViewAngle = "Front" }));
        Assert.False(InvestigationRunner.NeedsLandmarks(plan, new Sighting { ViewAngle = "BackThreeQuarter" }));
        Assert.False(InvestigationRunner.NeedsLandmarks(plan, new Sighting { ViewAngle = "Front", LandmarksJson = Match().ToJson() }));
        Assert.False(InvestigationRunner.NeedsLandmarks(null, new Sighting { ViewAngle = "Front" }));
    }
}
