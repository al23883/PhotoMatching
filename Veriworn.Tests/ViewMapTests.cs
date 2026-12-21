using System.Text.Json;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Imaging;
using Veriworn.Services.Investigations;
using Veriworn.Services.Vision;

namespace Veriworn.Tests;

/// <summary>Boxes the model gives in the picture it saw (a close-up, a zoom), mapped onto the whole photo in code.</summary>
public class ViewMapTests
{
    private static readonly int[] CloseUp = [200, 100, 500, 400];

    private static ViewMap MatchViews() => new ViewMap()
        .Add("match", "match")
        .Add("closeup", "match", CloseUp)
        .Add(ViewMap.FeatureView(12), "match", [600, 500, 100, 200])
        .Add("landmark-crest", "match", [400, 300, 200, 100])
        .AddZooms([new ZoomView("zoom-1", "match", [0, 500, 250, 250]), new ZoomView("zoom-2", "ref1", [100, 100, 300, 300])]);

    [Fact]
    public void A_box_on_the_whole_match_photo_stays_where_it_is()
    {
        Assert.Equal([100, 200, 50, 60], MatchViews().ResolveOn("match", "match", [100, 200, 50, 60]));
    }

    [Fact]
    public void A_box_on_the_shirt_close_up_maps_onto_the_photo()
    {
        Assert.Equal([250, 140, 100, 40], MatchViews().ResolveOn("match", "closeup", [100, 100, 200, 100]));
    }

    [Fact]
    public void A_box_on_a_feature_close_up_maps_onto_the_photo_however_the_name_is_written()
    {
        var views = MatchViews();
        // Feature #12's close-up is 100 x 200 thousandths from (600, 500): its middle is (650, 600).
        Assert.Equal([625, 550, 50, 100], views.ResolveOn("match", "feature-#12", [250, 250, 500, 500]));
        Assert.Equal([625, 550, 50, 100], views.ResolveOn("match", "Feature #12", [250, 250, 500, 500]));
    }

    [Fact]
    public void A_box_on_a_landmark_close_up_maps_onto_the_photo()
    {
        Assert.Equal([500, 300, 20, 50], MatchViews().ResolveOn("match", "landmark-crest", [500, 0, 100, 500]));
    }

    [Fact]
    public void A_box_on_a_zoom_of_the_match_photo_maps_onto_it()
    {
        Assert.Equal([125, 625, 25, 25], MatchViews().ResolveOn("match", "zoom-1", [500, 500, 100, 100]));
    }

    [Fact]
    public void A_box_on_a_zoom_of_a_reference_photo_marks_nothing_on_the_match_photo()
    {
        Assert.Null(MatchViews().ResolveOn("match", "zoom-2", [500, 500, 100, 100]));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("landmark-collar")]   // not shown in this request
    [InlineData("zoom-9")]            // more zooms than were made
    public void A_missing_or_unknown_view_is_taken_as_a_whole_photo_box(string? boxIn)
    {
        Assert.Equal([300, 400, 50, 50], MatchViews().ResolveOn("match", boxIn, [300, 400, 50, 50]));
    }

    [Fact]
    public void No_box_or_an_out_of_range_box_in_a_named_view_gives_nothing()
    {
        var views = MatchViews();
        Assert.Null(views.ResolveOn("match", "closeup", []));
        Assert.Null(views.ResolveOn("match", "closeup", null));
        Assert.Null(views.ResolveOn("match", "closeup", [900, 100, 400, 100]));
    }

    [Fact]
    public void Compare_maps_each_finding_from_its_own_view()
    {
        var features = Enumerable.Range(1, 4).ToDictionary(i => i, Feature);
        var result = new CompareResult("Yes", "Short", "Short", "", [
            new(1, "Consistent", "High", "in the close-up", [100, 100, 200, 100], "closeup"),
            new(2, "Consistent", "High", "older answer, no boxIn", [300, 200, 40, 40]),
            new(3, "Consistent", "High", "in a zoom of the reference", [500, 500, 100, 100], "zoom-2"),
            new(4, "Consistent", "High", "in a zoom of the match", [500, 500, 100, 100], "zoom-1"),
        ], [], "", "High");

        var c = InvestigationRunner.BuildComparison(1, result, features, views: MatchViews());
        string? Box(int id) => c.Findings.Single(f => f.ShirtFeatureId == id).MatchBox;
        Assert.Equal("250,140,100,40", Box(1));
        Assert.Equal("300,200,40,40", Box(2));
        Assert.Null(Box(3));
        Assert.Equal("125,625,25,25", Box(4));
    }

    [Fact]
    public void Compare_still_drops_every_box_when_one_is_in_pixels_of_a_picture_of_unknown_size()
    {
        var features = Enumerable.Range(1, 2).ToDictionary(i => i, Feature);
        // A close-up 1400 px wide answered in pixels: the in-range box would map somewhere plausible, so the check
        // must run on the boxes as given.
        var result = new CompareResult("Yes", "Short", "Short", "", [
            new(1, "Consistent", "High", "a", [400, 300, 80, 60], "closeup"),
            new(2, "Consistent", "High", "b", [900, 600, 300, 100], "closeup"),
        ], [], "", "High");
        var c = InvestigationRunner.BuildComparison(1, result, features, views: MatchViews());
        Assert.All(c.Findings, f => Assert.Null(f.MatchBox));
    }

    [Fact]
    public void Close_up_boxes_in_pixels_are_converted_when_one_runs_past_1000()
    {
        // A real answer: 1040 is past 1000, so every close-up box is in pixels, including those that look in range.
        // The whole-photo box in the same answer is in thousandths and stays as it is.
        var views = new ViewMap().Add("match", "match", size: (2048, 1366)).AddZooms([
            new ZoomView("zoom-2", "match", [360, 640, 220, 330], (1400, 1400)),
            new ZoomView("zoom-3", "match", [370, 780, 200, 220], (1400, 1030))]);
        var features = Enumerable.Range(1, 3).ToDictionary(i => i, Feature);
        var result = new CompareResult("Yes", "Short", "Short", "", [
            new(1, "Consistent", "Medium", "Z", [740, 30, 300, 900], "zoom-3"),
            new(2, "Consistent", "Medium", "crest", [760, 380, 240, 520], "zoom-2"),
            new(3, "Consistent", "Medium", "patch", [120, 800, 50, 90], "match"),
        ], [], "", "High");
        var c = InvestigationRunner.BuildComparison(1, result, features, views: views);
        string? Box(int id) => c.Findings.Single(f => f.ShirtFeatureId == id).MatchBox;
        Assert.Equal("476,786,43,193", Box(1));
        Assert.Equal("479,729,38,123", Box(2));
        Assert.Equal("120,800,50,90", Box(3));
    }

    [Fact]
    public void One_whole_photo_box_with_a_slip_does_not_move_the_others()
    {
        // A real answer: one width was given as 1180, and the eight correct boxes were shrunk as if they were pixels.
        int[][] boxes = [[290, 430, 500, 230], [520, 300, 120, 230], [640, 240, 220, 300], [120, 200, 780, 200], [290, 590, 480, 130],
            [280, 330, 420, 160], [260, 230, 1180, 450], [300, 640, 500, 300], [480, 500, 80, 140]];
        var views = new ViewMap().Add("ref1", "ref1", size: (1932, 2576)).Add("ref2", "ref2", size: (1932, 2576));
        var placed = FingerprintService.PlaceAll(boxes.Select((b, i) => Fp(i < 5 ? 1 : 2, [.. b], i < 5 ? "ref1" : "ref2")).ToList(), views, 2, out var lost);
        Assert.Equal(1, lost);
        Assert.Null(placed[6]);
        for (var i = 0; i < boxes.Length; i++)
            if (i != 6) Assert.Equal(string.Join(",", boxes[i]), placed[i]!.Value.Box);
    }

    [Fact]
    public void Whole_photo_boxes_really_given_in_pixels_are_still_converted()
    {
        var views = new ViewMap().Add("ref1", "ref1", size: (2000, 2500));
        var placed = FingerprintService.PlaceAll([Fp(1, [500, 1000, 1000, 500], "ref1"), Fp(1, [600, 1500, 200, 250], "ref1"), Fp(1, [200, 250, 400, 250], "ref1")], views, 1, out var lost);
        Assert.Equal(0, lost);
        Assert.Equal(["250,400,500,200", "300,600,100,100", "100,100,200,100"], placed.Select(p => p!.Value.Box));
    }

    [Theory]
    [InlineData(new[] { 1300, 0, 300, 700 }, new[] { 929, 0, 71, 500 })]   // over the edge: cut off there
    [InlineData(new[] { 1500, 0, 100, 100 }, null)]                        // off the picture
    public void Pixel_boxes_are_kept_on_the_picture(int[] box, int[]? expected) =>
        Assert.Equal(expected, Boxes.FromPixels(box, 1400, 1400)?.ToArray());

    [Fact]
    public void Compare_maps_before_checking_the_box_is_on_the_shirt()
    {
        // In close-up thousandths the box sits far right of the shirt box; on the photo it is inside it.
        var features = Enumerable.Range(1, 1).ToDictionary(i => i, Feature);
        var result = new CompareResult("Yes", "Short", "Short", "", [new(1, "Consistent", "High", "a", [800, 400, 60, 60], "closeup")], [], "", "High");
        var c = InvestigationRunner.BuildComparison(1, result, features, shirtBox: [250, 150, 400, 300], views: MatchViews());
        Assert.Equal("600,260,30,24", c.Findings.Single().MatchBox);
    }

    [Fact]
    public void A_fingerprint_box_lands_on_the_reference_photo_its_view_belongs_to()
    {
        var views = new ViewMap().Add("ref1", "ref1").Add("ref2", "ref2").Add("ref3", "ref3")
            .AddZooms([new ZoomView("zoom-1", "ref3", [200, 200, 400, 400])]);

        // On a reference photo, named in boxIn: that photo, even if referencePhoto says otherwise.
        Assert.Equal((2, "100,100,50,50"), FingerprintService.PlaceOnReference(Fp(1, [100, 100, 50, 50], "ref2"), views, 3));
        // On a zoom: the photo the zoom was cut from, the box mapped onto it.
        Assert.Equal((3, "400,400,40,40"), FingerprintService.PlaceOnReference(Fp(1, [500, 500, 100, 100], "zoom-1"), views, 3));
        // No boxIn or an unknown one: a whole-photo box on referencePhoto, as before.
        Assert.Equal((1, "100,100,50,50"), FingerprintService.PlaceOnReference(Fp(1, [100, 100, 50, 50], null), views, 3));
        Assert.Equal((3, "100,100,50,50"), FingerprintService.PlaceOnReference(Fp(3, [100, 100, 50, 50], "zoom-7"), views, 3));
        // A photo that doesn't exist, or no box.
        Assert.Null(FingerprintService.PlaceOnReference(Fp(4, [100, 100, 50, 50], null), views, 3));
        Assert.Null(FingerprintService.PlaceOnReference(Fp(1, [], "ref1"), views, 3));
    }

    /// <summary>A real answer (a goalkeeper shirt): close-ups measured in their pixels, whole photos in thousandths.</summary>
    [Fact]
    public void A_fingerprint_with_close_ups_in_pixels_keeps_every_box()
    {
        var views = FingerprintService.ReferenceViews([null, null, null, null, null, null],
        [
            new ZoomView("zoom-4", "ref4", [0, 220, 250, 250], (1050, 1400)),
            new ZoomView("zoom-6", "ref4", [300, 380, 450, 200], (1400, 829)),
            new ZoomView("zoom-8", "ref6", [340, 320, 300, 450], (526, 1400)),
        ]);
        var placed = FingerprintService.PlaceAll(
        [
            Fp(4, [280, 350, 850, 480], "zoom-6"), Fp(6, [100, 1230, 300, 80], "zoom-8"),
            Fp(4, [0, 150, 650, 450], "zoom-4"),   // in range, but pixels like the rest of the close-ups
            Fp(2, [280, 240, 180, 360], "ref2"),   // a whole photo: already thousandths
        ], views, 6, out var lost);

        Assert.Equal(0, lost);
        Assert.Equal([(4, "390,464,273,116"), (6, "397,716,171,25"), (4, "0,247,155,80"), (2, "280,240,180,360")], placed.Select(p => p!.Value));
    }

    [Fact]
    public void A_box_that_cannot_be_converted_is_lost_without_losing_the_others()
    {
        var views = FingerprintService.ReferenceViews([null, null], [new ZoomView("zoom-1", "ref1", [0, 0, 500, 500])]); // size not known
        var placed = FingerprintService.PlaceAll([Fp(1, [900, 900, 400, 400], "zoom-1"), Fp(2, [100, 100, 50, 50], "ref2"), Fp(2, [], "ref2")], views, 2, out var lost);
        Assert.Equal(1, lost);
        Assert.Null(placed[0]);
        Assert.Equal((2, "100,100,50,50"), placed[1]);
        Assert.Null(placed[2]);
    }

    [Fact]
    public void Older_answers_without_boxIn_still_read()
    {
        var json = """{"featureNumber":3,"result":"Consistent","certainty":"High","observation":"x","box":[1,2,30,40]}""";
        var f = JsonSerializer.Deserialize<CompareFinding>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Null(f.BoxIn);
        Assert.Equal([1, 2, 30, 40], f.Box);
    }

    private static FingerprintFeature Fp(int photo, List<int> box, string? boxIn) =>
        new("Crease", "Permanent", "chest", "d", 4, ["Front"], photo, box, null, boxIn);

    private static ShirtFeature Feature(int id) => new()
    {
        Id = id, Category = FeatureCategory.Crease, Permanence = Permanence.Permanent, Distinctiveness = 5,
        Description = "d", Region = "r", BestViews = "Front",
    };
}
