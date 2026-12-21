using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Imaging;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;

namespace Veriworn.Tests;

/// <summary>What each match photo is checked for: its own side only, marks and patterns first, never logos and sponsors.</summary>
public class CheckListTests
{
    private const int Front = 1, Back = 2;

    private static ShirtFeature F(int id, FeatureArea area, FeatureCategory category, int image, string box = "100,800,60,60", bool verified = false) =>
        new() { Id = id, Area = area, Category = category, RefImageId = image, RefBox = box, Region = "", Description = "", UserVerified = verified };

    private static readonly ShirtFeature Crest = F(1, FeatureArea.CrestPlacement, FeatureCategory.BadgeOrCrest, Front);
    private static readonly ShirtFeature Kit = F(2, FeatureArea.KitDesign, FeatureCategory.PatternAlignment, Front);
    private static readonly ShirtFeature Maze = F(3, FeatureArea.FabricPattern, FeatureCategory.PatternAlignment, Front);
    private static readonly ShirtFeature Rip = F(4, FeatureArea.RipsPullsAndHoles, FeatureCategory.DamageOrRepair, Front);
    private static readonly ShirtFeature HemMud = F(5, FeatureArea.MudAndStains, FeatureCategory.MudOrStain, Front);
    private static readonly ShirtFeature Name = F(6, FeatureArea.NameAndNumberPrint, FeatureCategory.NamePlacement, Back);
    private static readonly ShirtFeature BackMud = F(7, FeatureArea.MudAndStains, FeatureCategory.MudOrStain, Back);
    private static readonly ShirtFeature BackMaze = F(8, FeatureArea.FabricPattern, FeatureCategory.PatternAlignment, Back);

    private static readonly Shirt Raya = new()
    {
        LandmarksJson = new LandmarkSet(Front, "290,298,98,68", "590,270,105,98", "295,402,395,145").ToJson(),
        Images = [new ShirtImage { Id = Front, FileId = 101, View = ShirtView.Front }, new ShirtImage { Id = Back, FileId = 102, View = ShirtView.Back }],
    };
    private static readonly List<ShirtFeature> All = [Crest, Kit, Maze, Rip, HemMud, Name, BackMud, BackMaze];

    private static CompareSet Set(string viewAngle, ShirtView? picked = null) =>
        InvestigationRunner.BuildCompareSet(Raya, All, CompareSides.Of(new Sighting { ViewAngle = viewAngle, SourceImage = new SourceImage { View = picked } }), null, 700);

    [Theory]
    [InlineData("Front")]
    [InlineData("FrontThreeQuarter")]
    public void A_front_photo_is_never_compared_with_the_back(string angle)
    {
        var set = Set(angle);
        Assert.Equal([5, 4, 3], set.Features.Select(f => f.Id)); // mud, damage, pattern; no crest or kit design
        Assert.Equal([101], set.Prefix.Where(p => p.ImageFileId is not null).Select(p => p.ImageFileId!.Value).Distinct());
    }

    [Theory]
    [InlineData("Back")]
    [InlineData("BackThreeQuarter")]
    public void A_back_photo_is_never_compared_with_the_front(string angle)
    {
        var set = Set(angle);
        Assert.Equal([7, 8], set.Features.Select(f => f.Id));
        Assert.Equal([102], set.Prefix.Where(p => p.ImageFileId is not null).Select(p => p.ImageFileId!.Value).Distinct());
    }

    [Fact]
    public void The_view_picked_for_a_photo_wins_over_the_scan() => Assert.Equal([7, 8], Set("Front", ShirtView.Back).Features.Select(f => f.Id));

    [Theory]
    [InlineData("Partial")]
    [InlineData("Left")]
    public void A_view_that_could_show_either_is_left_whole(string angle) => Assert.Equal(CompareSide.All, Set(angle).Side);

    [Fact]
    public void Every_side_a_photo_can_have_gets_a_set() =>
        Assert.All(new[] { "Front", "FrontThreeQuarter", "Back", "BackThreeQuarter", "Left", "Right", "Partial", "" },
            a => Assert.Contains(CompareSides.Of(new Sighting { ViewAngle = a }), CompareSides.Every));

    [Fact]
    public void Alignment_is_checked_only_when_there_is_little_else_or_a_person_asked_for_it()
    {
        Assert.Equal([5, 1], CheckList.For([Crest, Kit, HemMud]).Select(f => f.Id));
        var asked = F(9, FeatureArea.CrestPlacement, FeatureCategory.BadgeOrCrest, Front, verified: true);
        Assert.Equal([5, 4, 9], CheckList.For([asked, Crest, HemMud, Rip]).Select(f => f.Id));
    }

    [Fact]
    public void Logo_and_sponsor_close_ups_are_sent_only_for_a_pattern_recorded_there()
    {
        var hemOnly = Set("Front");
        Assert.False(hemOnly.ShowLandmarks);
        Assert.DoesNotContain(hemOnly.Prefix, p => p.Text?.Contains("manufacturer logo") == true);
        Assert.Contains(hemOnly.Prefix, p => p.Text?.Contains("feature #5") == true); // the mud itself is shown close up

        var lm = LandmarkSet.Parse(Raya.LandmarksJson);
        Assert.True(CheckList.PatternNearLandmarks(lm, [F(10, FeatureArea.FabricPattern, FeatureCategory.PatternAlignment, Front, "320,390,60,60")]));
        Assert.False(CheckList.PatternNearLandmarks(lm, [F(11, FeatureArea.MudAndStains, FeatureCategory.MudOrStain, Front, "320,390,60,60")]));
    }

    [Theory]
    [InlineData("mud and maze", null, true)]
    [InlineData("mud and maze", "badge", true)]
    [InlineData("mud and maze", " mud and maze ", false)]
    [InlineData(null, null, false)]
    public void A_shirt_analysed_for_something_else_needs_analysing_again(string? notes, string? analysedWith, bool changed) =>
        Assert.Equal(changed, new Shirt { FingerprintStatus = FingerprintStatus.Ready, Notes = notes, FingerprintNotes = analysedWith }.NotesChanged);
}
