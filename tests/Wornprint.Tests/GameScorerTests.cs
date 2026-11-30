using Wornprint.Core.Domain;
using Wornprint.Core.Matching;

namespace Wornprint.Tests;

public class GameScorerTests
{
    private static int _id = 1000;
    private static ShirtFeature F(int d, Permanence p = Permanence.Permanent) =>
        new() { Id = ++_id, Distinctiveness = d, Permanence = p, Category = FeatureCategory.PatternAlignment };
    private static ScoredFinding S(ShirtFeature f, FindingResult r, string c = "High") => new(f, r, c, "obs");
    private static GamePhoto P(MatchVerdict v, params ScoredFinding[] fs) => new(0, v, ReviewStatus.Unreviewed, fs);

    [Fact]
    public void Different_details_in_different_photos_add_up_to_a_match()
    {
        // Each photo alone only shows a couple of details (not enough for a Match on its own)...
        var a = F(5); var b = F(4); var c = F(4); var d = F(3);
        var photo1 = P(MatchVerdict.ProbableMatch, S(a, FindingResult.Consistent), S(b, FindingResult.Consistent));
        var photo2 = P(MatchVerdict.ProbableMatch, S(c, FindingResult.Consistent), S(d, FindingResult.Consistent));
        Assert.NotEqual(MatchVerdict.Match, EvidenceScorer.Score(photo1.Findings, true).Verdict);

        // ...but together the game has four distinctive permanent details agreeing.
        var game = GameScorer.Score("Everton v Palace", [photo1, photo2]);
        Assert.Equal(MatchVerdict.Match, game.Verdict);
        Assert.Equal(2, game.PhotosCombined);
        Assert.Equal(4, game.DistinctiveAgreements);
    }

    [Fact]
    public void The_same_detail_in_several_photos_counts_once()
    {
        var a = F(5);
        var once = GameScorer.Score("G", [P(MatchVerdict.Inconclusive, S(a, FindingResult.Consistent))]);
        var thrice = GameScorer.Score("G", [
            P(MatchVerdict.Inconclusive, S(a, FindingResult.Consistent)),
            P(MatchVerdict.Inconclusive, S(a, FindingResult.Consistent)),
            P(MatchVerdict.Inconclusive, S(a, FindingResult.Consistent))]);
        Assert.Equal(once.Score, thrice.Score);
        Assert.Equal(1, thrice.DistinctiveAgreements);
    }

    [Fact]
    public void Repeated_sightings_raise_certainty()
    {
        var a = F(5);
        var oneMedium = GameScorer.Score("G", [P(MatchVerdict.Inconclusive, S(a, FindingResult.Consistent, "Medium"))]);
        var twoMedium = GameScorer.Score("G", [
            P(MatchVerdict.Inconclusive, S(a, FindingResult.Consistent, "Medium")),
            P(MatchVerdict.Inconclusive, S(a, FindingResult.Consistent, "Medium"))]);
        Assert.True(twoMedium.Score > oneMedium.Score, $"{twoMedium.Score} > {oneMedium.Score}");
        Assert.Equal("High", GameScorer.Combine(["Medium", "Medium"]));
        Assert.Equal("Medium", GameScorer.Combine(["Low", "Low"]));
    }

    [Fact]
    public void A_mismatching_photo_is_set_aside_not_averaged_in()
    {
        var a = F(5); var b = F(5); var c = F(4); var x = F(5);
        var good = P(MatchVerdict.Match, S(a, FindingResult.Consistent), S(b, FindingResult.Consistent), S(c, FindingResult.Consistent));
        var otherShirt = P(MatchVerdict.NotMatch, S(x, FindingResult.Inconsistent));
        var withIt = GameScorer.Score("G", [good, otherShirt]);
        var without = GameScorer.Score("G", [good]);
        Assert.Equal(without.Score, withIt.Score);
        Assert.Equal(MatchVerdict.Match, withIt.Verdict);
        Assert.Equal(1, withIt.PhotosSetAside);
        Assert.Contains("half-time", withIt.Explanation);
    }

    [Fact]
    public void Examiner_decisions_win()
    {
        var a = F(5); var b = F(5); var c = F(4);
        var strong = new GamePhoto(1, MatchVerdict.Match, ReviewStatus.Rejected,
            [S(a, FindingResult.Consistent), S(b, FindingResult.Consistent), S(c, FindingResult.Consistent)]);
        var game = GameScorer.Score("G", [strong]);
        Assert.Equal(MatchVerdict.NotMatch, game.Verdict); // the only photo was rejected
        Assert.Equal(0, game.PhotosCombined);
    }

    [Fact]
    public void A_game_with_only_mismatches_is_not_a_match()
    {
        var game = GameScorer.Score("G", [P(MatchVerdict.NotMatch, S(F(5), FindingResult.Inconsistent))]);
        Assert.Equal(MatchVerdict.NotMatch, game.Verdict);
        Assert.Equal(0, game.Score);
    }

    [Fact]
    public void Design_level_agreement_still_proves_nothing()
    {
        var game = GameScorer.Score("G", [
            P(MatchVerdict.Inconclusive, S(F(1), FindingResult.Consistent), S(F(2), FindingResult.Consistent)),
            P(MatchVerdict.Inconclusive, S(F(2), FindingResult.Consistent))]);
        Assert.Equal(0, game.Score);
        Assert.Equal(MatchVerdict.Inconclusive, game.Verdict);
    }
}

/// <summary>Burst shots of the same moment are one look at the shirt.</summary>
public class BurstTests
{
    private static int _id = 9000;
    private static ShirtFeature F(int d) => new() { Id = ++_id, Distinctiveness = d, Permanence = Permanence.Permanent, Category = FeatureCategory.PatternAlignment };
    private static ScoredFinding S(ShirtFeature f, string c = "Medium") => new(f, FindingResult.Consistent, c, "obs");

    [Fact]
    public void A_burst_does_not_make_a_detail_more_certain()
    {
        var a = F(5);
        // Two independent photos: Medium + Medium combine to High.
        var separate = GameScorer.Score("G", [
            new GamePhoto(1, MatchVerdict.Inconclusive, ReviewStatus.Unreviewed, [S(a)], 0x0F0F0F0F0F0F0F0FL),
            new GamePhoto(2, MatchVerdict.Inconclusive, ReviewStatus.Unreviewed, [S(a)], unchecked((long)0xF0F0F0F0F0F0F0F0UL))]);
        // The same two readings from a burst (hashes 2 bits apart): still one Medium look.
        var burst = GameScorer.Score("G", [
            new GamePhoto(1, MatchVerdict.Inconclusive, ReviewStatus.Unreviewed, [S(a)], 0x0F0F0F0F0F0F0F0FL),
            new GamePhoto(2, MatchVerdict.Inconclusive, ReviewStatus.Unreviewed, [S(a)], 0x0F0F0F0F0F0F0F0CL)]);
        Assert.True(separate.Score > burst.Score, $"{separate.Score} > {burst.Score}");
        Assert.Contains("burst", burst.Explanation);
        Assert.DoesNotContain("burst", separate.Explanation);
    }

    [Fact]
    public void Different_details_in_a_burst_still_add_up()
    {
        var a = F(5); var b = F(5);
        var r = GameScorer.Score("G", [
            new GamePhoto(1, MatchVerdict.Inconclusive, ReviewStatus.Unreviewed, [S(a, "High")], 42),
            new GamePhoto(2, MatchVerdict.Inconclusive, ReviewStatus.Unreviewed, [S(b, "High")], 43)]);
        Assert.Equal(2, r.DistinctiveAgreements);
    }

    [Fact]
    public void Photos_without_a_hash_are_never_treated_as_a_burst()
    {
        var p = new GamePhoto(1, MatchVerdict.Inconclusive, ReviewStatus.Unreviewed, []);
        Assert.Equal(2, GameScorer.Bursts([p, p with { ComparisonId = 2 }]).Count);
    }

    [Fact]
    public void Picture_hash_sees_a_resaved_photo_as_the_same_and_another_scene_as_different()
    {
        using var scene = new SkiaSharp.SKBitmap(640, 480);
        using (var c = new SkiaSharp.SKCanvas(scene))
        {
            c.Clear(SkiaSharp.SKColors.DarkGreen);
            using var p = new SkiaSharp.SKPaint { Color = SkiaSharp.SKColors.Red };
            c.DrawRect(250, 120, 120, 220, p);
        }
        using var brighter = new SkiaSharp.SKBitmap(640, 480);
        using (var c = new SkiaSharp.SKCanvas(brighter))
        using (var p = new SkiaSharp.SKPaint { ColorFilter = SkiaSharp.SKColorFilter.CreateLighting(SkiaSharp.SKColors.White, new SkiaSharp.SKColor(20, 20, 20)) })
            c.DrawBitmap(scene, 0, 0, p);
        using var other = new SkiaSharp.SKBitmap(640, 480);
        using (var c = new SkiaSharp.SKCanvas(other))
        {
            c.Clear(SkiaSharp.SKColors.DarkGreen);
            using var p = new SkiaSharp.SKPaint { Color = SkiaSharp.SKColors.Red };
            c.DrawRect(40, 300, 300, 120, p);
        }
        var h = Wornprint.Core.Vision.ImageLoader.PictureHash(scene);
        Assert.True(Wornprint.Core.Vision.ImageLoader.HashDistance(h, Wornprint.Core.Vision.ImageLoader.PictureHash(brighter)) <= GameScorer.BurstDistance);
        Assert.True(Wornprint.Core.Vision.ImageLoader.HashDistance(h, Wornprint.Core.Vision.ImageLoader.PictureHash(other)) > GameScorer.BurstDistance);
    }
}
