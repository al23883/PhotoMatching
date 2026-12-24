using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Matching;

namespace Veriworn.Tests;

public class GameMatchRuleTests
{
    private static ShirtFeature F(FeatureArea a, FeatureCategory c = FeatureCategory.Other) => PhotoMatchRuleTests.F(a, c);
    private static ScoredFinding M(ShirtFeature f) => PhotoMatchRuleTests.Match(f);

    private static readonly ShirtFeature Rip = F(FeatureArea.RipsPullsAndHoles);
    private static readonly ShirtFeature Peel = F(FeatureArea.DamagedOrPeelingPrint);
    private static readonly ShirtFeature Letters = F(FeatureArea.NameAndNumberPrint, FeatureCategory.LetteringDefect);
    private static readonly ShirtFeature SleevePattern = F(FeatureArea.SleeveSponsorAndPatchPlacement, FeatureCategory.PatternAlignment);
    private static readonly ShirtFeature Mud1 = F(FeatureArea.MudAndStains);
    private static readonly ShirtFeature Mud2 = F(FeatureArea.MudAndStains);
    private static readonly ShirtFeature Mud3 = F(FeatureArea.MudAndStains);

    private static int _photo;
    // Hashes far apart (alternating bit patterns), so photos are separate unless a test says otherwise.
    private static GamePhoto P(params ScoredFinding[] fs) => new(++_photo, ReviewStatus.Unreviewed, fs, PictureHash: null);
    private static GameScore Score(params GamePhoto[] photos) =>
        GameScorer.Score("Arsenal v Everton (2024-05-19)", photos, "Arsenal v Everton", new DateOnly(2024, 5, 19));

    [Fact]
    public void Three_matching_photos_with_four_features_is_a_full_photo_match()
    {
        var g = Score(P(M(Rip), M(Peel)), P(M(Letters), M(Rip)), P(M(SleevePattern), M(Peel)));
        Assert.Equal(GameMatchLevel.Full, g.Level);
        Assert.Equal(MatchVerdict.Match, g.Verdict);
        Assert.Equal(3, g.PhotosCombined);
        Assert.Equal(4, g.DistinctiveAgreements);
        Assert.True(g.Confirmed);
    }

    [Fact]
    public void Three_photos_with_only_three_different_features_is_a_single_photo_match() =>
        Assert.Equal(GameMatchLevel.SinglePhoto, Score(P(M(Rip), M(Peel)), P(M(Letters), M(Rip)), P(M(Letters), M(Peel))).Level);

    [Fact]
    public void Four_features_need_two_that_are_not_mud()
    {
        // The rip in every photo plus three different marks: 4 features, but only 1 is placement, pattern or damage.
        var g = Score(P(M(Rip), M(Mud1)), P(M(Rip), M(Mud2)), P(M(Rip), M(Mud3)));
        Assert.Equal(4, g.DistinctiveAgreements);
        Assert.Equal(1, g.NonMudAgreements);
        Assert.Equal(GameMatchLevel.SinglePhoto, g.Level);
    }

    [Fact]
    public void One_or_two_matching_photos_is_a_single_photo_match()
    {
        Assert.Equal(GameMatchLevel.SinglePhoto, Score(P(M(Rip), M(Peel))).Level);
        Assert.Equal(GameMatchLevel.SinglePhoto, Score(P(M(Rip), M(Peel)), P(M(Letters), M(SleevePattern))).Level);
    }

    [Fact]
    public void A_photo_that_does_not_fit_is_another_shirt_when_the_game_has_a_match()
    {
        var g = Score(P(M(Rip), M(Peel)), P(M(Letters), M(Rip)), P(M(SleevePattern), M(Peel)),
            P(M(Rip), PhotoMatchRuleTests.NoMatch(Letters)));
        Assert.Equal(GameMatchLevel.Full, g.Level);
        Assert.Equal(MatchVerdict.Match, g.Verdict);
        Assert.Empty(g.ContradictingComparisonIds!);
        Assert.Single(g.OtherShirtComparisonIds!);
        Assert.Contains("looks like a different shirt", g.Explanation);
    }

    [Fact]
    public void A_photo_that_does_not_fit_contradicts_a_game_with_no_match()
    {
        var g = Score(P(M(Rip), PhotoMatchRuleTests.NoMatch(Letters)));
        Assert.Equal(GameMatchLevel.Contradicted, g.Level);
        Assert.Equal(MatchVerdict.NotMatch, g.Verdict);
        Assert.Single(g.ContradictingComparisonIds!);
        Assert.Empty(g.OtherShirtComparisonIds!);
    }

    [Fact]
    public void A_photo_the_examiner_rejected_is_left_out()
    {
        var bad = P(M(Rip), PhotoMatchRuleTests.NoMatch(Letters)) with { Review = ReviewStatus.Rejected };
        Assert.Equal(GameMatchLevel.Full, Score(P(M(Rip), M(Peel)), P(M(Letters), M(Rip)), P(M(SleevePattern), M(Peel)), bad).Level);
    }

    [Fact]
    public void A_photo_of_another_player_does_not_contradict()
    {
        var otherPlayer = P(M(Rip), PhotoMatchRuleTests.NoMatch(Letters)) with { SightingConfirmed = false };
        Assert.Equal(GameMatchLevel.Full, Score(P(M(Rip), M(Peel)), P(M(Letters), M(Rip)), P(M(SleevePattern), M(Peel)), otherPlayer).Level);
    }

    [Fact]
    public void A_burst_of_near_identical_shots_counts_as_one_photo()
    {
        var g = Score(
            P(M(Rip), M(Peel)) with { PictureHash = 0b1111 },
            P(M(Letters), M(Rip)) with { PictureHash = 0b1110 },
            P(M(SleevePattern), M(Peel)) with { PictureHash = 0b1100 });
        Assert.Equal(1, g.PhotosCombined);
        Assert.Equal(GameMatchLevel.SinglePhoto, g.Level);
    }

    [Fact]
    public void Photos_without_a_hash_are_never_a_burst() =>
        Assert.Equal(3, Score(P(M(Rip), M(Peel)), P(M(Letters), M(Rip)), P(M(SleevePattern), M(Peel))).PhotosCombined);

    [Fact]
    public void The_match_date_plays_no_part_in_the_matching()
    {
        GamePhoto[] photos = [P(M(Rip), M(Peel)), P(M(Letters), M(Rip)), P(M(SleevePattern), M(Peel))];
        var undated = GameScorer.Score("Arsenal v Everton", photos, "Arsenal v Everton", null);
        var dated = GameScorer.Score("Arsenal v Everton", photos, "Arsenal v Everton", new DateOnly(2024, 5, 19));
        Assert.True(undated.Confirmed);
        Assert.Equal(GameMatchLevel.Full, undated.Level);
        Assert.Equal(dated.Explanation, undated.Explanation);
    }

    [Fact]
    public void A_game_the_photos_do_not_name_is_not_confirmed() =>
        Assert.False(GameScorer.Score("Unknown event", [P(M(Rip), M(Peel))]).Confirmed);

    [Fact]
    public void Marks_line_up_only_on_an_unwashed_shirt()
    {
        GamePhoto[] photos = [P(M(Rip), M(Mud1)), P(M(Letters), M(Peel)), P(M(SleevePattern), M(Peel))];
        Assert.True(GameScorer.Score("G", photos, "G", new DateOnly(2024, 1, 1), washed: false).MarksLineUp);
        Assert.False(GameScorer.Score("G", photos, "G", new DateOnly(2024, 1, 1), washed: true).MarksLineUp);
    }

    [Fact]
    public void A_photo_with_marks_missing_on_an_unwashed_shirt_is_left_out_or_contradicts_when_nothing_matches()
    {
        GamePhoto[] photos = [P(M(Rip), M(Peel)) with { MarksMissingOnShirt = 1 }, P(M(Letters), M(Rip)), P(M(SleevePattern), M(Peel))];
        Assert.Equal(GameMatchLevel.Full, GameScorer.Score("G", photos, "G", new DateOnly(2024, 1, 1), washed: true).Level);
        var unwashed = GameScorer.Score("G", photos, "G", new DateOnly(2024, 1, 1), washed: false);
        Assert.Equal(GameMatchLevel.SinglePhoto, unwashed.Level);
        Assert.Equal([photos[0].ComparisonId], unwashed.OtherShirtComparisonIds);
        Assert.Equal(GameMatchLevel.Contradicted, GameScorer.Score("G", [photos[0]], "G", new DateOnly(2024, 1, 1), washed: false).Level);
    }
}
