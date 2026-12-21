using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;

namespace Veriworn.Tests;

public class ExaminerOverrideTests
{
    private static int _id = 20000;

    private static Dictionary<int, ShirtFeature> Features(int n = 4) =>
        Enumerable.Range(0, n).Select(_ => new ShirtFeature { Id = ++_id, Area = FeatureArea.FabricPattern, Permanence = Permanence.Permanent })
            .ToDictionary(f => f.Id);

    /// <summary>A photo the AI couldn't read: every feature Low certainty, so Inconclusive.</summary>
    private static Comparison Unclear(Dictionary<int, ShirtFeature> features, string game = "Tottenham v Everton") => new()
    {
        Id = ++_id,
        Sighting = new Sighting { SourceImage = new SourceImage { Id = _id, EventName = game } },
        Findings = features.Keys.Select(f => new FeatureFinding { ShirtFeatureId = f, Result = FindingResult.Consistent, Certainty = "Low", Observation = "Faint." }).ToList(),
    };

    [Fact]
    public void Examiner_answers_replace_the_ais_and_the_rules_run_on_them()
    {
        var features = Features();
        var c = Unclear(features);
        InvestigationRunner.Rescore(c, features);
        Assert.Equal(MatchVerdict.Inconclusive, c.Verdict);

        c.Findings[0].ExaminerAnswer = FeatureAnswer.Match;
        c.Findings[1].ExaminerAnswer = FeatureAnswer.Match;
        InvestigationRunner.Rescore(c, features);
        Assert.Equal(MatchVerdict.Match, c.Verdict);
        Assert.Equal(2, c.Score);

        c.Findings[2].ExaminerAnswer = FeatureAnswer.NoMatch;
        InvestigationRunner.Rescore(c, features);
        Assert.Equal(MatchVerdict.NotMatch, c.Verdict);
        Assert.Equal(FeatureAnswer.NoMatch, FeatureAreas.AnswerOf(c.Findings[2]));
    }

    /// <summary>In between, or impossible to check: neither helps the photo match nor rules it out.</summary>
    [Theory]
    [InlineData(FeatureAnswer.Partial, "3 of 4")]
    [InlineData(FeatureAnswer.CantSee, "2 of 4")]
    public void A_partial_or_unverifiable_detail_counts_neither_way(FeatureAnswer answer, string seen)
    {
        var features = Features();
        var c = Unclear(features);
        c.Findings[0].ExaminerAnswer = FeatureAnswer.Match;
        c.Findings[1].ExaminerAnswer = answer;
        InvestigationRunner.Rescore(c, features);
        Assert.Equal((MatchVerdict.Inconclusive, 1), (c.Verdict, c.Score));   // not a second match

        c.Findings[2].ExaminerAnswer = FeatureAnswer.Match;
        InvestigationRunner.Rescore(c, features);
        Assert.Equal((MatchVerdict.Match, 2), (c.Verdict, c.Score));          // and not a contradiction
        Assert.Equal(0, c.Findings[1].Weight);
        Assert.Contains($"{seen} features could be seen clearly", c.ScoringExplanation);
        Assert.False(FeatureAreas.IsConfirmed(c.Findings[1], FeatureArea.FabricPattern));
    }

    [Fact]
    public void A_confirmed_photo_counts_as_a_match_for_its_game()
    {
        var features = Features();
        var c = Unclear(features);
        c.Review = ReviewStatus.Confirmed;
        InvestigationRunner.Rescore(c, features);
        Assert.Equal(MatchVerdict.Match, c.Verdict);

        var game = InvestigationRunner.ScoreGames([c], features).Single();
        Assert.Equal(GameMatchLevel.SinglePhoto, game.Level);
        Assert.Contains("confirmed as a match by the examiner", game.Explanation);
    }

    [Fact]
    public void Three_confirmed_photos_with_four_examiner_matched_features_make_a_full_photo_match()
    {
        var features = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Unclear(features)).ToList();
        foreach (var p in photos)
        {
            p.Review = ReviewStatus.Confirmed;
            foreach (var f in p.Findings) f.ExaminerAnswer = FeatureAnswer.Match;
        }
        var game = InvestigationRunner.ScoreGames(photos, features).Single();
        Assert.Equal(GameMatchLevel.Full, game.Level);
        Assert.Equal(MatchVerdict.Match, game.Verdict);
    }

    [Fact]
    public void The_kit_control_leaves_examiner_answers_alone()
    {
        var features = Features(1);
        var a = Unclear(features, "Roma v Everton");
        var b = Unclear(features);
        foreach (var c in new[] { a, b })
        {
            c.Findings[0].Certainty = "High";
            c.Findings[0].Observation = InvestigationRunner.FineCheckMark + " same.";
        }
        b.Findings[0].ExaminerAnswer = FeatureAnswer.Match;

        InvestigationRunner.ApplyKitControl([a, b]);
        Assert.Equal("High", a.Findings[0].Certainty);   // only one game left in play, so nothing to control against
        Assert.Equal(FeatureAnswer.Match, FeatureAreas.AnswerOf(b.Findings[0]));
    }
}
