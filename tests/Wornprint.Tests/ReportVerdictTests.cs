using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;
using Wornprint.Data.Services;

namespace Wornprint.Tests;

public class ReportVerdictTests
{
    private static Comparison Photo(int id, string game) => new()
    {
        Id = id,
        Sighting = new Sighting { SourceImage = new SourceImage { Id = id, EventName = game } },
    };

    private static GameScore Game(string name, MatchVerdict verdict, int score) =>
        new(name, verdict, score, 1, 0, 0, [], "");

    private static ReportEvent Event(string label, params int[] images) =>
        new(label, "Confirmed", "", images.ToList(), []);

    [Fact]
    public void Report_events_take_the_calculated_game_verdict_not_the_ais()
    {
        var comparisons = new[] { Photo(1, "Arsenal v Everton"), Photo(2, "Arsenal v Everton"), Photo(3, "Leeds v Spurs") };
        var games = new[] { Game("Arsenal v Everton", MatchVerdict.ProbableMatch, 64), Game("Leeds v Spurs", MatchVerdict.NotMatch, 12) };
        var report = new ReportResult("", "", [Event("Worn v Everton", 1, 2), Event("Leeds away", 3)], [], []);

        var events = InvestigationRunner.WithCodeVerdicts(report, comparisons, games).Events;

        Assert.Equal(MatchVerdict.ProbableMatch, events[0].Verdict);
        Assert.Equal(64, events[0].Score);
        Assert.Equal("Arsenal v Everton", events[0].Game);
        Assert.Equal("Strong", events[0].Confidence);
        Assert.Equal("Excluded", events[1].Confidence);
    }

    [Fact]
    public void An_event_that_cannot_be_tied_to_a_game_is_left_as_written()
    {
        var report = new ReportResult("", "", [Event("Unknown match", 99)], [], []);
        var e = InvestigationRunner.WithCodeVerdicts(report, [Photo(1, "A v B")], [Game("A v B", MatchVerdict.Match, 90)]).Events.Single();
        Assert.Null(e.Verdict);
        Assert.Equal("Confirmed", e.Confidence);
    }
}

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
