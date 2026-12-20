using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Matching;

namespace Veriworn.Tests;

/// <summary>Grading spec sections 3 and 4: how features, photos and games are judged. Fixed counts only.</summary>
public class PhotoMatchRuleTests
{
    private static int _id = 20_000;
    internal static ShirtFeature F(FeatureArea area) => new() { Id = ++_id, Area = area, Category = FeatureCategory.Other, Permanence = Permanence.Permanent };
    internal static ScoredFinding Match(ShirtFeature f, string certainty = "High") => new(f, FindingResult.Consistent, certainty, "agrees");
    internal static ScoredFinding NoMatch(ShirtFeature f, string certainty = "High") => new(f, FindingResult.Inconsistent, certainty, "differs");
    internal static ScoredFinding Hidden(ShirtFeature f) => new(f, FindingResult.NotVisible, "Low", "hidden");

    private static readonly ShirtFeature Crest = F(FeatureArea.CrestPlacement);
    private static readonly ShirtFeature Sponsor = F(FeatureArea.FrontSponsorPlacement);
    private static readonly ShirtFeature Name = F(FeatureArea.NameAndNumberPrint);
    private static readonly ShirtFeature Pattern = F(FeatureArea.FabricPattern);
    private static readonly ShirtFeature Mud1 = F(FeatureArea.MudAndStains);
    private static readonly ShirtFeature Mud2 = F(FeatureArea.MudAndStains);
    private static readonly ShirtFeature Kit = F(FeatureArea.KitDesign);
    private static readonly ShirtFeature Crease = F(FeatureArea.NotCompared);

    // ---- answers -----------------------------------------------------------------------------

    [Theory]
    [InlineData(FindingResult.Consistent, "High", FeatureAnswer.Match)]
    [InlineData(FindingResult.Consistent, "Medium", FeatureAnswer.Match)]
    [InlineData(FindingResult.Consistent, "Low", FeatureAnswer.CantSee)]
    [InlineData(FindingResult.Inconsistent, "High", FeatureAnswer.NoMatch)]
    [InlineData(FindingResult.Inconsistent, "Medium", FeatureAnswer.NoMatch)]
    [InlineData(FindingResult.Inconsistent, "Low", FeatureAnswer.CantSee)]
    [InlineData(FindingResult.NotVisible, "High", FeatureAnswer.CantSee)]
    public void Only_clear_readings_are_match_or_no_match(FindingResult result, string certainty, FeatureAnswer expected) =>
        Assert.Equal(expected, FeatureAreas.Answer(result, certainty));

    [Fact]
    public void A_finding_the_examiner_removed_is_cant_see() =>
        Assert.Equal(FeatureAnswer.CantSee, FeatureAreas.Answer(FindingResult.Consistent, "High", rejected: true));

    [Theory]
    [InlineData(FeatureCategory.BadgeOrCrest, "chest", FeatureArea.CrestPlacement)]
    [InlineData(FeatureCategory.SponsorPrint, "centre chest", FeatureArea.FrontSponsorPlacement)]
    [InlineData(FeatureCategory.SponsorPrint, "upper back below collar", FeatureArea.BackSponsorPlacement)]
    [InlineData(FeatureCategory.LetteringDefect, "name", FeatureArea.NameAndNumberPrint)]
    [InlineData(FeatureCategory.PatternAlignment, "", FeatureArea.FabricPattern)]
    [InlineData(FeatureCategory.MudOrStain, "", FeatureArea.MudAndStains)]
    [InlineData(FeatureCategory.Crease, "", FeatureArea.NotCompared)]
    public void Older_features_get_an_area_from_their_category(FeatureCategory c, string region, FeatureArea expected) =>
        Assert.Equal(expected, FeatureAreas.FromCategory(c, region));

    [Fact]
    public void Uniqueness_follows_the_spec()
    {
        Assert.True(FeatureAreas.IsUnique(FeatureArea.CrestPlacement));
        Assert.False(FeatureAreas.IsUnique(FeatureArea.KitDesign));
        Assert.False(FeatureAreas.IsUnique(FeatureArea.NotCompared));
        Assert.True(FeatureAreas.IsUnique(FeatureArea.FabricPattern, patternVaries: true));
        Assert.False(FeatureAreas.IsUnique(FeatureArea.FabricPattern, patternVaries: false));
        Assert.True(FeatureAreas.IsUnique(FeatureArea.MudAndStains, washed: false));
        Assert.False(FeatureAreas.IsUnique(FeatureArea.MudAndStains, washed: true));
    }

    // ---- one photo ---------------------------------------------------------------------------

    [Fact]
    public void Two_unique_features_matching_is_a_photo_match()
    {
        var r = EvidenceScorer.Score([Match(Crest), Match(Sponsor), Hidden(Name)], true);
        Assert.Equal(MatchVerdict.Match, r.Verdict);
        Assert.Equal(2, r.Score);
        Assert.False(r.Contradicted);
    }

    [Fact]
    public void One_unique_feature_is_not_enough() =>
        Assert.Equal(MatchVerdict.Inconclusive, EvidenceScorer.Score([Match(Crest), Hidden(Sponsor)], true).Verdict);

    [Fact]
    public void A_matching_mark_can_count_but_never_on_its_own()
    {
        Assert.Equal(MatchVerdict.Match, EvidenceScorer.Score([Match(Crest), Match(Mud1)], true).Verdict);
        Assert.Equal(MatchVerdict.Inconclusive, EvidenceScorer.Score([Match(Mud1), Match(Mud2)], true).Verdict);
    }

    [Fact]
    public void One_clear_contradiction_rules_the_photo_out()
    {
        var r = EvidenceScorer.Score([Match(Crest), Match(Sponsor), Match(Pattern), NoMatch(Name, "Medium")], true);
        Assert.Equal(MatchVerdict.NotMatch, r.Verdict);
        Assert.True(r.Contradicted);
    }

    [Fact]
    public void A_blurred_disagreement_is_cant_see_never_no_match()
    {
        var r = EvidenceScorer.Score([Match(Crest), Match(Sponsor), NoMatch(Name, "Low")], true);
        Assert.Equal(MatchVerdict.Match, r.Verdict);
        Assert.False(r.Contradicted);
    }

    [Fact]
    public void A_borderline_agreement_does_not_count() =>
        Assert.Equal(MatchVerdict.Inconclusive, EvidenceScorer.Score([Match(Crest), Match(Sponsor, "Low")], true).Verdict);

    [Fact]
    public void A_mark_on_the_shirt_missing_in_the_photo_does_not_rule_it_out()
    {
        var r = EvidenceScorer.Score([Match(Crest), Match(Sponsor), NoMatch(Mud1)], true, washed: false);
        Assert.Equal(MatchVerdict.Match, r.Verdict);
    }

    [Fact]
    public void A_mark_in_the_photo_missing_on_an_unwashed_shirt_is_a_contradiction()
    {
        Assert.True(EvidenceScorer.Score([Match(Crest), Match(Sponsor)], true, washed: false, marksMissingOnShirt: 1).Contradicted);
        // Washed, or not yet answered: the mark may simply have been washed out.
        Assert.False(EvidenceScorer.Score([Match(Crest), Match(Sponsor)], true, washed: true, marksMissingOnShirt: 1).Contradicted);
        Assert.False(EvidenceScorer.Score([Match(Crest), Match(Sponsor)], true, washed: null, marksMissingOnShirt: 1).Contradicted);
    }

    [Fact]
    public void Standard_features_never_count_towards_a_match_but_can_contradict()
    {
        Assert.Equal(MatchVerdict.Inconclusive, EvidenceScorer.Score([Match(Crest), Match(Kit)], true).Verdict);
        Assert.True(EvidenceScorer.Score([Match(Crest), Match(Sponsor), NoMatch(Kit)], true).Contradicted);
    }

    [Fact]
    public void Details_outside_the_spec_list_never_count_either_way()
    {
        Assert.Equal(MatchVerdict.Inconclusive, EvidenceScorer.Score([Match(Crest), Match(Crease)], true).Verdict);
        Assert.Equal(MatchVerdict.Match, EvidenceScorer.Score([Match(Crest), Match(Sponsor), NoMatch(Crease)], true).Verdict);
    }

    [Fact]
    public void Pattern_counts_only_when_it_varies_shirt_to_shirt()
    {
        Assert.Equal(MatchVerdict.Match, EvidenceScorer.Score([Match(Crest), Match(Pattern)], true, patternVaries: true).Verdict);
        Assert.Equal(MatchVerdict.Inconclusive, EvidenceScorer.Score([Match(Crest), Match(Pattern)], true, patternVaries: false).Verdict);
    }

    [Fact]
    public void Mud_does_not_count_on_a_washed_shirt() =>
        Assert.Equal(MatchVerdict.Inconclusive, EvidenceScorer.Score([Match(Crest), Match(Mud1)], true, washed: true).Verdict);

    [Fact]
    public void A_photo_of_someone_else_is_not_used_but_is_not_a_contradiction()
    {
        var r = EvidenceScorer.Score([Match(Crest), Match(Sponsor)], sightingConfirmed: false);
        Assert.Equal(MatchVerdict.NotMatch, r.Verdict);
        Assert.False(r.Contradicted);
    }

    [Fact]
    public void There_is_no_score_out_of_100()
    {
        var r = EvidenceScorer.Score([Match(Crest), Match(Sponsor), Match(Name), Match(Pattern)], true);
        Assert.Equal(4, r.Score);
        Assert.DoesNotContain("/100", r.Explanation);
    }
}
