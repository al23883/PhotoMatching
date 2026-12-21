using System.Text.Json;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;
using Veriworn.Services.Vision;

namespace Veriworn.Tests;

/// <summary>A Remembrance poppy on only one of the two shirts discounts the photo, without counting against its game.</summary>
public class PoppyRuleTests
{
    private static readonly Dictionary<int, ShirtFeature> Features = new[]
    {
        PhotoMatchRuleTests.F(FeatureArea.CrestPlacement), PhotoMatchRuleTests.F(FeatureArea.FrontSponsorPlacement),
        PhotoMatchRuleTests.F(FeatureArea.FabricPattern), PhotoMatchRuleTests.F(FeatureArea.NameAndNumberPrint),
    }.ToDictionary(f => f.Id);

    private static CompareResult Result(string? onShirt, string? inPhoto, string result = "Consistent") => new("Yes", "Short", "Short", "",
        Features.Keys.Select(id => new CompareFinding(id, result, "High", "seen", [], "match")).ToList(), [], "", "High", onShirt, inPhoto);

    private static Comparison Photo(int id, string? onShirt, string? inPhoto, string result = "Consistent", ReviewStatus review = ReviewStatus.Unreviewed)
    {
        var c = InvestigationRunner.BuildComparison(id, Result(onShirt, inPhoto, result), Features);
        c.Id = id;
        c.Review = review;
        c.Sighting = new Sighting { SourceImage = new SourceImage { Id = id, EventName = "Liverpool" } };
        return c;
    }

    private static string Note(string description) =>
        JsonSerializer.Serialize(new[] { new AdditionalObservation("BadgeOrCrest", "Centre chest", description) });

    [Theory]
    [InlineData("Yes", "No", true)]
    [InlineData("No", "Yes", true)]
    [InlineData("Yes", "Yes", false)]
    [InlineData("No", "No", false)]
    [InlineData("Unsure", "Yes", false)]
    [InlineData("Yes", "Unsure", false)]
    [InlineData(null, null, false)]
    public void Only_a_clear_difference_discounts_the_photo(string? onShirt, string? inPhoto, bool discounted)
    {
        var c = Photo(1, onShirt, inPhoto);
        Assert.Equal(discounted ? MatchVerdict.NotMatch : MatchVerdict.Match, c.Verdict);
        // closestMatch.js looks for these exact words.
        Assert.Equal(discounted, c.ScoringExplanation.Contains("Not used: only one of the shirts has a Remembrance poppy"));
    }

    [Fact]
    public void Three_discounted_photos_are_not_a_photo_match()
    {
        var game = InvestigationRunner.ScoreGames([Photo(1, "No", "Yes"), Photo(2, "No", "Yes"), Photo(3, "No", "Yes")], Features).Single();
        Assert.Equal(GameMatchLevel.None, game.Level);
        Assert.Equal(MatchVerdict.NotMatch, game.Verdict);
    }

    [Fact]
    public void A_discounted_photo_does_not_count_against_its_game()
    {
        var game = InvestigationRunner.ScoreGames([Photo(1, "No", "No"), Photo(2, "No", "Yes", "Inconsistent")], Features).Single();
        Assert.Equal(GameMatchLevel.SinglePhoto, game.Level);
        Assert.Empty(game.ContradictingComparisonIds);
    }

    [Fact]
    public void A_photo_the_examiner_confirmed_still_counts()
    {
        var c = Photo(1, "No", "Yes", review: ReviewStatus.Confirmed);
        InvestigationRunner.Rescore(c, Features);
        Assert.Equal(MatchVerdict.Match, c.Verdict);
        Assert.Equal(GameMatchLevel.SinglePhoto, InvestigationRunner.ScoreGames([c], Features, humanDecisions: true).Single().Level);
    }

    [Fact]
    public void The_answers_carry_over_when_a_later_run_reuses_the_comparison()
    {
        var old = new Sighting { Comparison = Photo(1, "No", "Yes") };
        var copy = InvestigationRunner.CloneSighting(old, 2, 3, withComparison: true, Features).Comparison!;
        Assert.Equal(("No", "Yes", MatchVerdict.NotMatch), (copy.PoppyOnShirt, copy.PoppyInPhoto, copy.Verdict));
    }

    [Theory]
    // As the AI worded it in results saved before the poppy was asked about.
    [InlineData("A red Remembrance poppy is heat-pressed here. The reference shirt has no poppy and no trace of one.", true)]
    [InlineData("There is a red embroidered remembrance poppy on the centre chest. The reference shirt shows plain textured fabric there, with no patch or trace of one.", true)]
    [InlineData("Red heat-pressed Remembrance poppy present; none appears on the reference shirt in its front photo.", true)]
    [InlineData("A red poppy on the chest.", false)]
    [InlineData("A red poppy on the chest, as on the reference shirt.", false)]
    [InlineData("No poppy can be seen. The reference shirt has none either.", false)]
    [InlineData("Mud on the chest. The reference shirt has no mud here.", false)]
    public void Older_results_are_read_from_their_notes(string note, bool discounted)
    {
        var c = Photo(1, null, null);
        c.AdditionalObservationsJson = Note(note);
        InvestigationRunner.ApplyCurrentRules([c], Features);
        Assert.Equal(discounted ? MatchVerdict.NotMatch : MatchVerdict.Match, c.Verdict);
    }

    [Fact]
    public void An_answer_given_wins_over_the_notes()
    {
        var c = Photo(1, "Yes", "Yes");
        c.AdditionalObservationsJson = Note("A red poppy is here. The reference shirt has no other marks.");
        Assert.False(Poppies.Mismatch(c));
    }
}
