using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;
using Veriworn.Services.Vision;

namespace Veriworn.Tests;

/// <summary>A match photo is compared only with the side of the shirt picked for it.</summary>
public class CompareSideTests
{
    private static Shirt Shirt(params ShirtView[] views) => new()
    {
        Id = 1, Images = views.Select((v, i) => new ShirtImage { Id = i + 1, FileId = 100 + i, View = v }).ToList(),
    };

    private static ShirtFeature Feature(int id, int? image, string bestViews = "") =>
        new() { Id = id, RefImageId = image, BestViews = bestViews, Area = FeatureArea.RipsPullsAndHoles, Region = "", Description = "" };

    private static readonly Shirt Whole = Shirt(ShirtView.Front, ShirtView.Back, ShirtView.ClubBadge, ShirtView.RightSleeve, ShirtView.Left);
    private static readonly List<ShirtFeature> Features = [Feature(1, 1), Feature(2, 2), Feature(3, 3), Feature(4, 4), Feature(5, 5)];

    private static CompareSet Set(ShirtView? picked) =>
        InvestigationRunner.BuildCompareSet(Whole, Features, CompareSides.Of(picked), null, 700);

    [Theory]
    [InlineData(ShirtView.Front, new[] { 1, 3 })]
    [InlineData(ShirtView.Sponsor, new[] { 1, 3 })]
    [InlineData(ShirtView.Back, new[] { 2 })]
    [InlineData(ShirtView.Right, new[] { 4 })]
    [InlineData(ShirtView.RightSleeve, new[] { 4 })]
    [InlineData(ShirtView.Left, new[] { 5 })]
    [InlineData(null, new[] { 1, 2, 3, 4, 5 })]      // not picked: the whole shirt, nothing guessed
    public void A_photo_gets_only_the_side_picked_for_it(ShirtView? picked, int[] expected)
    {
        var set = Set(picked);
        Assert.Equal(expected, set.Features.Select(f => f.Id));
        Assert.Equal(expected, set.RefImages.Select(r => r.Image.Id).Order());
        Assert.Equal(expected.Select(i => 99 + i), set.Prefix.Where(p => p.ImageFileId is not null).Select(p => p.ImageFileId!.Value).Order());
    }

    [Fact]
    public void A_reference_photo_keeps_its_name_in_every_set()
    {
        var whole = Set(null).RefImages.ToDictionary(r => r.Image.Id, r => r.Name);
        Assert.All(Set(ShirtView.Back).RefImages, r => Assert.Equal(whole[r.Image.Id], r.Name));
    }

    [Theory]
    [InlineData("Front", CompareSide.Front)]
    [InlineData("Back", CompareSide.Back)]
    [InlineData("Front,Left", CompareSide.Front | CompareSide.Left)]
    [InlineData("Left,Sleeve", CompareSide.Left | CompareSide.Right)]
    [InlineData("", CompareSide.All)]
    public void A_feature_with_no_photo_goes_by_its_best_views(string views, CompareSide expected) =>
        Assert.Equal(expected, CompareSides.Of(Feature(9, null, views), Whole.Images));

    [Fact]
    public void The_other_sides_features_are_left_out_of_the_result()
    {
        var result = new CompareResult("Yes", "Short", "Short", "", [new(1, "Consistent", "High", "seen", [], "match")], [], "", "High");
        var c = InvestigationRunner.BuildComparison(1, result, Set(ShirtView.Front).Features.ToDictionary(f => f.Id));
        Assert.Equal([1, 3], c.Findings.Select(f => f.ShirtFeatureId!.Value));
    }

    [Fact]
    public void A_back_photo_of_a_shirt_with_no_back_details_still_gets_a_result()
    {
        var sighting = new Sighting { Id = 5, SourceImage = new SourceImage { View = ShirtView.Back } };
        var c = InvestigationRunner.NothingToCompare(sighting, "Short", CompareSide.Back);
        Assert.Equal(5, c.SightingId);
        Assert.Equal(ShirtView.Back, c.ComparedView);
        Assert.Empty(c.Findings);
        Assert.Contains("no details are recorded for the back", c.Assessment);
    }

    [Fact]
    public void A_copied_comparison_remembers_the_view_it_was_made_with()
    {
        var old = new Sighting { Comparison = new Comparison { ComparedView = ShirtView.Front } };
        Assert.Equal(ShirtView.Front, InvestigationRunner.CloneSighting(old, 2, 3, withComparison: true).Comparison!.ComparedView);
    }

    [Fact]
    public async Task The_first_photo_of_a_side_finishes_before_the_others_of_that_side_start()
    {
        var set = Set(ShirtView.Front);
        var release = new TaskCompletionSource();
        var secondRan = false;
        var first = set.WarmFirstAsync(() => release.Task, CancellationToken.None);
        var second = set.WarmFirstAsync(() => { secondRan = true; return Task.CompletedTask; }, CancellationToken.None);
        Assert.False(secondRan);
        release.SetResult();
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(secondRan);
    }
}
