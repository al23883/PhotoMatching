using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Matching;

namespace Veriworn.Tests;

public class GameMatchRuleTests
{
    private static ShirtFeature F(FeatureArea a) => PhotoMatchRuleTests.F(a);
    private static ScoredFinding M(ShirtFeature f) => PhotoMatchRuleTests.Match(f);

    private static readonly ShirtFeature Crest = F(FeatureArea.CrestPlacement);
    private static readonly ShirtFeature Sponsor = F(FeatureArea.FrontSponsorPlacement);
    private static readonly ShirtFeature Name = F(FeatureArea.NameAndNumberPrint);
    private static readonly ShirtFeature Sleeve = F(FeatureArea.SleeveSponsorAndPatchPlacement);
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
        var g = Score(P(M(Crest), M(Sponsor)), P(M(Name), M(Crest)), P(M(Sleeve), M(Sponsor)));
        Assert.Equal(GameMatchLevel.Full, g.Level);
        Assert.Equal(MatchVerdict.Match, g.Verdict);
        Assert.Equal(3, g.PhotosCombined);
        Assert.Equal(4, g.DistinctiveAgreements);
        Assert.True(g.Confirmed);
    }

    [Fact]
    public void Three_photos_with_only_three_different_features_is_a_single_photo_match() =>
        Assert.Equal(GameMatchLevel.SinglePhoto, Score(P(M(Crest), M(Sponsor)), P(M(Name), M(Crest)), P(M(Name), M(Sponsor))).Level);

    [Fact]
    public void Four_features_need_two_that_are_not_mud()
    {
        // Crest in every photo plus three different marks: 4 features, but only 1 is placement, pattern or damage.
        var g = Score(P(M(Crest), M(Mud1)), P(M(Crest), M(Mud2)), P(M(Crest), M(Mud3)));
        Assert.Equal(4, g.DistinctiveAgreements);
        Assert.Equal(1, g.NonMudAgreements);
        Assert.Equal(GameMatchLevel.SinglePhoto, g.Level);
    }

    [Fact]
    public void One_or_two_matching_photos_is_a_single_photo_match()
    {
        Assert.Equal(GameMatchLevel.SinglePhoto, Score(P(M(Crest), M(Sponsor))).Level);
        Assert.Equal(GameMatchLevel.SinglePhoto, Score(P(M(Crest), M(Sponsor)), P(M(Name), M(Sleeve))).Level);
    }

    [Fact]
    public void Any_clear_contradiction_in_the_game_blocks_the_match()
    {
        var g = Score(P(M(Crest), M(Sponsor)), P(M(Name), M(Crest)), P(M(Sleeve), M(Sponsor)),
            P(M(Crest), PhotoMatchRuleTests.NoMatch(Name)));
        Assert.Equal(GameMatchLevel.Contradicted, g.Level);
        Assert.Equal(MatchVerdict.NotMatch, g.Verdict);
        Assert.Single(g.ContradictingComparisonIds!);
    }

    [Fact]
    public void A_photo_the_examiner_rejected_is_left_out()
    {
        var bad = P(M(Crest), PhotoMatchRuleTests.NoMatch(Name)) with { Review = ReviewStatus.Rejected };
        Assert.Equal(GameMatchLevel.Full, Score(P(M(Crest), M(Sponsor)), P(M(Name), M(Crest)), P(M(Sleeve), M(Sponsor)), bad).Level);
    }

    [Fact]
    public void A_photo_of_another_player_does_not_contradict()
    {
        var otherPlayer = P(M(Crest), PhotoMatchRuleTests.NoMatch(Name)) with { SightingConfirmed = false };
        Assert.Equal(GameMatchLevel.Full, Score(P(M(Crest), M(Sponsor)), P(M(Name), M(Crest)), P(M(Sleeve), M(Sponsor)), otherPlayer).Level);
    }

    [Fact]
    public void A_burst_of_near_identical_shots_counts_as_one_photo()
    {
        var g = Score(
            P(M(Crest), M(Sponsor)) with { PictureHash = 0b1111 },
            P(M(Name), M(Crest)) with { PictureHash = 0b1110 },
            P(M(Sleeve), M(Sponsor)) with { PictureHash = 0b1100 });
        Assert.Equal(1, g.PhotosCombined);
        Assert.Equal(GameMatchLevel.SinglePhoto, g.Level);
    }

    [Fact]
    public void Photos_without_a_hash_are_never_a_burst() =>
        Assert.Equal(3, Score(P(M(Crest), M(Sponsor)), P(M(Name), M(Crest)), P(M(Sleeve), M(Sponsor))).PhotosCombined);

    [Fact]
    public void A_game_without_a_date_is_not_confirmed()
    {
        var g = GameScorer.Score("Arsenal v Everton", [P(M(Crest), M(Sponsor))], "Arsenal v Everton", null);
        Assert.False(g.Confirmed);
    }

    [Fact]
    public void Marks_line_up_only_on_an_unwashed_shirt()
    {
        GamePhoto[] photos = [P(M(Crest), M(Mud1)), P(M(Name), M(Sponsor)), P(M(Sleeve), M(Sponsor))];
        Assert.True(GameScorer.Score("G", photos, "G", new DateOnly(2024, 1, 1), washed: false).MarksLineUp);
        Assert.False(GameScorer.Score("G", photos, "G", new DateOnly(2024, 1, 1), washed: true).MarksLineUp);
    }

    [Fact]
    public void Missing_marks_contradict_once_the_shirt_is_known_to_be_unwashed()
    {
        GamePhoto[] photos = [P(M(Crest), M(Sponsor)) with { MarksMissingOnShirt = 1 }, P(M(Name), M(Crest)), P(M(Sleeve), M(Sponsor))];
        Assert.Equal(GameMatchLevel.Full, GameScorer.Score("G", photos, "G", new DateOnly(2024, 1, 1), washed: true).Level);
        Assert.Equal(GameMatchLevel.Contradicted, GameScorer.Score("G", photos, "G", new DateOnly(2024, 1, 1), washed: false).Level);
    }
}
