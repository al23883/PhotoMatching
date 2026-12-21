using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;

namespace Veriworn.Tests;

/// <summary>Where a badge, sponsor, name or number sits counts for less than marks, damage and random patterns.</summary>
public class AlignmentRuleTests
{
    private static ShirtFeature F(FeatureArea a, FeatureCategory c = FeatureCategory.Other) => PhotoMatchRuleTests.F(a, c);
    private static ScoredFinding M(ShirtFeature f) => PhotoMatchRuleTests.Match(f);
    private static ScoredFinding No(ShirtFeature f) => PhotoMatchRuleTests.NoMatch(f);

    private static readonly ShirtFeature Badge = F(FeatureArea.CrestPlacement, FeatureCategory.BadgeOrCrest);
    private static readonly ShirtFeature Sponsor = F(FeatureArea.FrontSponsorPlacement, FeatureCategory.SponsorPrint);
    private static readonly ShirtFeature Patch = F(FeatureArea.SleeveSponsorAndPatchPlacement, FeatureCategory.SleevePatch);
    private static readonly ShirtFeature Number = F(FeatureArea.NameAndNumberPrint, FeatureCategory.NumberPlacement);
    private static readonly ShirtFeature Pattern = F(FeatureArea.FabricPattern, FeatureCategory.PatternAlignment);
    private static readonly ShirtFeature Rip = F(FeatureArea.RipsPullsAndHoles, FeatureCategory.DamageOrRepair);
    private static readonly ShirtFeature Mud = F(FeatureArea.MudAndStains, FeatureCategory.MudOrStain);

    [Theory]
    [InlineData(FeatureArea.CrestPlacement, FeatureCategory.BadgeOrCrest, true)]
    [InlineData(FeatureArea.BackSponsorPlacement, FeatureCategory.SponsorPrint, true)]
    [InlineData(FeatureArea.NameAndNumberPrint, FeatureCategory.NamePlacement, true)]
    [InlineData(FeatureArea.CrestPlacement, FeatureCategory.PatternAlignment, false)]    // a random pattern crossing the badge
    [InlineData(FeatureArea.NameAndNumberPrint, FeatureCategory.LetteringDefect, false)] // a flaw in the print
    [InlineData(FeatureArea.FabricPattern, FeatureCategory.PatternAlignment, false)]
    [InlineData(FeatureArea.MudAndStains, FeatureCategory.MudOrStain, false)]
    [InlineData(FeatureArea.RipsPullsAndHoles, FeatureCategory.SleevePatch, false)]
    public void Only_where_things_sit_is_alignment(FeatureArea area, FeatureCategory category, bool alignment) =>
        Assert.Equal(alignment, FeatureAreas.IsAlignment(F(area, category)));

    [Fact]
    public void A_pattern_that_is_the_same_on_every_shirt_only_shows_alignment() =>
        Assert.True(FeatureAreas.IsAlignment(F(FeatureArea.CrestPlacement, FeatureCategory.PatternAlignment), patternVaries: false));

    [Fact]
    public void Alignment_alone_never_makes_a_match()
    {
        var r = EvidenceScorer.Score([M(Badge), M(Sponsor), M(Patch), M(Number)], true);
        Assert.Equal(MatchVerdict.Inconclusive, r.Verdict);
        Assert.Equal(1, r.Score);
    }

    [Fact]
    public void One_alignment_detail_adds_nothing_and_two_add_one()
    {
        Assert.Equal(MatchVerdict.Inconclusive, EvidenceScorer.Score([M(Rip), M(Badge)], true).Verdict);
        Assert.Equal(MatchVerdict.Match, EvidenceScorer.Score([M(Rip), M(Badge), M(Sponsor)], true).Verdict);
        Assert.Equal(3, EvidenceScorer.Score([M(Rip), M(Pattern), M(Badge), M(Sponsor), M(Patch)], true).Score);
    }

    [Fact]
    public void Marks_and_patterns_weigh_twice_an_alignment_detail() =>
        Assert.Equal([1, 1, 0.5], EvidenceScorer.Score([M(Mud), M(Pattern), M(Badge)], true).Weights);

    [Fact]
    public void One_alignment_mismatch_does_not_rule_a_photo_out_but_two_do()
    {
        var one = EvidenceScorer.Score([M(Rip), M(Pattern), No(Badge)], true);
        Assert.Equal(MatchVerdict.Match, one.Verdict);
        Assert.DoesNotContain("Ruled out", one.Explanation);
        Assert.True(EvidenceScorer.Score([M(Rip), M(Pattern), No(Badge), No(Sponsor)], true).Contradicted);
        // A mark, flaw or pattern detail still does it alone.
        Assert.True(EvidenceScorer.Score([M(Rip), M(Badge), M(Sponsor), No(Pattern)], true).Contradicted);
    }

    [Fact]
    public void An_alignment_mismatch_the_examiner_set_rules_the_photo_out() =>
        Assert.True(EvidenceScorer.Score([M(Rip), M(Pattern), No(Badge) with { ByExaminer = true, SetByExaminer = true }], true).Contradicted);

    [Fact]
    public void A_game_counts_all_its_alignment_details_as_one()
    {
        GamePhoto[] photos = [.. Enumerable.Range(1, 3).Select(i => new GamePhoto(i, ReviewStatus.Unreviewed, [M(Rip), M(Badge), M(Sponsor), M(Patch), M(Number)]))];
        var g = GameScorer.Score("G", photos, "G", new DateOnly(2024, 1, 1));
        Assert.Equal(2, g.DistinctiveAgreements);
        Assert.Equal(GameMatchLevel.SinglePhoto, g.Level);
        Assert.Equal(Rip.Id, g.AgreeingFeatureIds[0]); // the strongest is named first
    }

    [Fact]
    public void Older_results_are_scored_again_as_they_are_read()
    {
        var c = new Comparison
        {
            Verdict = MatchVerdict.Match, Score = 2, SightingConfirmed = true,
            Findings = [.. new[] { Badge, Sponsor }.Select(f => new FeatureFinding { ShirtFeatureId = f.Id, Result = FindingResult.Consistent, Certainty = "High", Observation = "agrees" })],
        };
        InvestigationRunner.ApplyCurrentRules([c], new Dictionary<int, ShirtFeature> { [Badge.Id] = Badge, [Sponsor.Id] = Sponsor });
        Assert.Equal(MatchVerdict.Inconclusive, c.Verdict);
        Assert.Equal(1, c.Score);
    }
}
