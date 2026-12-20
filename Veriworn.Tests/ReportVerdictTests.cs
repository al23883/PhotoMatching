using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;
using Veriworn.Services.Vision;

namespace Veriworn.Tests;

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
