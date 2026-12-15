using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;
using Wornprint.Data.Services;

namespace Wornprint.Tests;

public class FindingRejectionTests
{
    private static int _id = 500;

    private static (Comparison C, Dictionary<int, ShirtFeature> Features) Strong()
    {
        var features = Enumerable.Range(0, 4)
            .Select(_ => new ShirtFeature { Id = ++_id, Permanence = Permanence.Permanent, Distinctiveness = 5, Category = FeatureCategory.NamePlacement })
            .ToDictionary(f => f.Id);
        var c = new Comparison
        {
            Findings = features.Keys.Select(id => new FeatureFinding { ShirtFeatureId = id, Result = FindingResult.Consistent, Certainty = "High", Observation = "Lines up." }).ToList(),
        };
        InvestigationRunner.Rescore(c, features);
        return (c, features);
    }

    [Fact]
    public void Removing_details_lowers_the_photo_score_without_ai()
    {
        var (c, features) = Strong();
        var before = c.Score;
        foreach (var f in c.Findings.Take(3)) f.Rejected = true;
        InvestigationRunner.Rescore(c, features);
        Assert.True(c.Score < before);
        Assert.NotEqual(MatchVerdict.Match, c.Verdict);
        Assert.All(c.Findings.Where(f => f.Rejected), f => Assert.Equal(0, f.Weight));
    }

    [Fact]
    public void Restoring_a_detail_gives_back_the_original_score()
    {
        var (c, features) = Strong();
        var before = (c.Verdict, c.Score);
        c.Findings[0].Rejected = true;
        InvestigationRunner.Rescore(c, features);
        c.Findings[0].Rejected = false;
        InvestigationRunner.Rescore(c, features);
        Assert.Equal(before, (c.Verdict, c.Score));
    }

    [Fact]
    public void A_removed_detail_does_not_count_towards_the_game()
    {
        var (c, features) = Strong();
        c.Sighting = new Sighting { SourceImage = new SourceImage { Id = 1, EventName = "A v B" } };
        var before = InvestigationRunner.ScoreGames([c], features).Single();
        foreach (var f in c.Findings.Take(3)) f.Rejected = true;
        var after = InvestigationRunner.ScoreGames([c], features).Single();
        Assert.True(after.Score < before.Score);
        // One feature left: the photo no longer counts as a match, so nothing from it counts for the game.
        Assert.Equal(0, after.DistinctiveAgreements);
    }
}
