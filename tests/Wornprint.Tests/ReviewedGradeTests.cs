using Wornprint.Core.Domain;
using Wornprint.Core.Grading;
using Wornprint.Core.Matching;
using Wornprint.Data.Services;

namespace Wornprint.Tests;

/// <summary>
/// The grade follows the examiner's decisions on the results page: photos confirmed (Match) or rejected (Not a match),
/// and games excluded in the report builder. Examiner decisions win over the AI's verdict.
/// </summary>
public class ReviewedGradeTests
{
    private static int _id = 40000;
    private const string Game = "Arsenal v Everton";
    private static readonly DateOnly Date = new(2024, 5, 19);

    private static Dictionary<int, ShirtFeature> Features() => new[]
    {
        new ShirtFeature { Id = ++_id, Area = FeatureArea.FabricPattern, Permanence = Permanence.Permanent },
        new ShirtFeature { Id = ++_id, Area = FeatureArea.MudAndStains, Permanence = Permanence.MatchSpecific },
    }.ToDictionary(f => f.Id);

    /// <summary>
    /// A photo the AI couldn't read clearly (Low certainty everywhere). mudLinesUp: the AI reads the mud mark as clearly
    /// matching; mudConfirmed: the examiner set the mud feature to Match on the results page.
    /// </summary>
    private static Comparison Photo(Dictionary<int, ShirtFeature> features, ReviewStatus review = ReviewStatus.Unreviewed,
        bool mudLinesUp = false, string game = Game, bool mudConfirmed = false) => new()
    {
        Id = ++_id,
        Review = review,
        Sighting = new Sighting { SourceImage = new SourceImage { Id = _id, EventName = game, EventDate = Date } },
        Findings = features.Values.Select(f => new FeatureFinding
        {
            ShirtFeatureId = f.Id,
            Result = FindingResult.Consistent,
            Certainty = mudLinesUp && f.Area == FeatureArea.MudAndStains ? "High" : "Low",
            Observation = "Seen.",
            ExaminerAnswer = mudConfirmed && f.Area == FeatureArea.MudAndStains ? FeatureAnswer.Match : null,
        }).ToList(),
    };

    private static GradingAnswers Answers(bool washed) => new()
    {
        PreChecks = Enum.GetValues<PreCheck>().ToDictionary(p => p, _ => YesNoCantTell.Yes),
        Washed = washed,
        Wear = WearEvidence.None,
        PlayerSpec = YesNoCantTell.Yes,
        Genuine = YesNoCantTell.Yes,
    };

    private static GradeOutcome Grade(IEnumerable<Comparison> photos, Dictionary<int, ShirtFeature> features, bool washed = true,
        params string[] excludedGames)
    {
        var used = photos.Where(c => !excludedGames.Contains(InvestigationRunner.EventLabel(c.Sighting!.SourceImage!))).ToList();
        return GradeEngine.Evaluate(Answers(washed), InvestigationRunner.ScoreGames(used, features, washed: washed, humanDecisions: true));
    }

    [Fact]
    public void Three_confirmed_photos_of_one_game_make_a_10()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).ToList();
        var o = Grade(photos, f);
        Assert.Equal(Core.Grading.Grade.G10, o.Grade);
        Assert.Equal(PhotoMatchResult.ThreePhotos, o.PhotoMatch);
        Assert.Equal("Your shirt has been photo-matched to Arsenal v Everton on 19 May 2024 in 3 match photos.",
            GradeWording.Summary(o, Answers(true), "Saka", "2023-24"));
    }

    [Fact]
    public void Three_confirmed_photos_unwashed_with_an_examiner_confirmed_match_mark_make_a_10_star()
    {
        var f = Features();
        var photos = new[] { Photo(f, ReviewStatus.Confirmed, mudConfirmed: true), Photo(f, ReviewStatus.Confirmed), Photo(f, ReviewStatus.Confirmed) };
        var o = Grade(photos, f, washed: false);
        Assert.Equal(Core.Grading.Grade.G10Star, o.Grade);
        Assert.Equal("Your shirt has been photo-matched to Arsenal v Everton on 19 May 2024 in 3 match photos and remains unwashed, " +
            "with match marks visible in the photos.", GradeWording.Summary(o, Answers(false), "Saka", "2023-24"));

        // Unwashed but no match mark in any photo: a 10, not 10★.
        var plain = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).ToList();
        Assert.Equal(Core.Grading.Grade.G10, Grade(plain, f, washed: false).Grade);
    }

    [Theory]
    [InlineData(1, "1 match photo")]
    [InlineData(2, "2 match photos")]
    public void One_or_two_confirmed_photos_make_a_9(int count, string words)
    {
        var f = Features();
        var o = Grade(Enumerable.Range(0, count).Select(_ => Photo(f, ReviewStatus.Confirmed)), f);
        Assert.Equal(Core.Grading.Grade.G9, o.Grade);
        Assert.Equal($"Your shirt has been photo-matched to Arsenal v Everton on 19 May 2024 in {words}, with nothing contradicting it.",
            GradeWording.Summary(o, Answers(true), "Saka", "2023-24"));
    }

    [Fact]
    public void Rejecting_photos_lowers_the_grade_step_by_step()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).ToList();
        Assert.Equal(Core.Grading.Grade.G10, Grade(photos, f).Grade);

        photos[0].Review = ReviewStatus.Rejected;
        Assert.Equal(Core.Grading.Grade.G9, Grade(photos, f).Grade);

        photos[1].Review = ReviewStatus.Rejected;
        photos[2].Review = ReviewStatus.Rejected;
        var none = Grade(photos, f);
        Assert.Equal(PhotoMatchResult.No, none.PhotoMatch);
        Assert.Equal(Core.Grading.Grade.G5, none.Grade);   // player spec, no photo match, no documents
    }

    [Fact]
    public void Unreviewed_unclear_photos_do_not_count_until_the_examiner_confirms_them()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f)).ToList();
        Assert.Equal(Core.Grading.Grade.G5, Grade(photos, f).Grade);
    }

    [Fact]
    public void Excluding_the_matched_game_takes_its_photo_match_away_and_including_it_brings_it_back()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).ToList();
        var label = InvestigationRunner.EventLabel(photos[0].Sighting!.SourceImage!);
        Assert.Equal(Core.Grading.Grade.G5, Grade(photos, f, true, label).Grade);
        Assert.Equal(Core.Grading.Grade.G10, Grade(photos, f).Grade);
    }

    [Fact]
    public void Excluding_a_second_game_leaves_one_game_to_grade()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed))
            .Append(Photo(f, ReviewStatus.Confirmed, game: "Chelsea v Spurs")).ToList();
        // Two games qualify: a shirt can only be matched to one, so it waits for review.
        var both = Grade(photos, f);
        Assert.Null(both.Grade);
        Assert.True(both.NeedsReview);

        var other = InvestigationRunner.EventLabel(photos[^1].Sighting!.SourceImage!);
        Assert.Equal(Core.Grading.Grade.G10, Grade(photos, f, true, other).Grade);
    }

    [Fact]
    public void Each_confirmed_photo_counts_separately_even_near_identical_shots()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).ToList();
        foreach (var p in photos) p.Sighting!.SourceImage!.PictureHash = 0x0F0F0F0F0F0F0F0FL;
        Assert.Equal(Core.Grading.Grade.G10, Grade(photos, f).Grade);
    }

    [Fact]
    public void A_mud_match_the_ai_reads_does_not_give_10_star_until_the_examiner_confirms_it()
    {
        var f = Features();
        var photos = new[] { Photo(f, ReviewStatus.Confirmed, mudLinesUp: true), Photo(f, ReviewStatus.Confirmed), Photo(f, ReviewStatus.Confirmed) };
        Assert.Equal(Core.Grading.Grade.G10, Grade(photos, f, washed: false).Grade);

        photos[0].Findings.Single(x => f[x.ShirtFeatureId!.Value].Area == FeatureArea.MudAndStains).ExaminerAnswer = FeatureAnswer.Match;
        Assert.Equal(Core.Grading.Grade.G10Star, Grade(photos, f, washed: false).Grade);
    }

    /// <summary>A photo the AI reads clearly: every feature High certainty, matching or not.</summary>
    private static Comparison Clear(Dictionary<int, ShirtFeature> features, FindingResult result) => new()
    {
        Id = ++_id,
        SightingConfirmed = true,
        Sighting = new Sighting { SourceImage = new SourceImage { Id = _id, EventName = Game, EventDate = Date } },
        Findings = features.Values.Select(f => new FeatureFinding
            { ShirtFeatureId = f.Id, Result = result, Certainty = "High", Observation = "Clear." }).ToList(),
    };

    [Fact]
    public void Photos_the_ai_reads_as_matches_only_count_once_the_examiner_confirms_them()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Clear(f, FindingResult.Consistent)).ToList();
        var o = Grade(photos, f, washed: false);
        Assert.Equal(PhotoMatchResult.No, o.PhotoMatch);
        Assert.Equal(Core.Grading.Grade.G5, o.Grade);
        Assert.Contains(o.Steps, s => s.Contains("Confirm them on the results page"));

        photos[0].Review = ReviewStatus.Confirmed;
        Assert.Equal(Core.Grading.Grade.G9, Grade(photos, f, washed: false).Grade);
    }

    [Fact]
    public void A_contradiction_only_the_ai_reads_waits_for_the_examiner_and_does_not_lower_the_grade()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).Append(Clear(f, FindingResult.Inconsistent)).ToList();
        var o = Grade(photos, f);
        Assert.Equal(Core.Grading.Grade.G10, o.Grade);
        Assert.Contains(o.ReviewReasons, r => r.Contains("waiting for your decision"));

        // The examiner rejects it (not this shirt in the photo): nothing left to decide.
        photos[^1].Review = ReviewStatus.Rejected;
        Assert.Empty(Grade(photos, f).ReviewReasons);
    }

    [Fact]
    public void A_permanent_feature_the_examiner_sets_to_no_match_contradicts_the_game()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).Append(Clear(f, FindingResult.Inconsistent)).ToList();
        var pattern = photos[^1].Findings.Single(x => f[x.ShirtFeatureId!.Value].Area == FeatureArea.FabricPattern);
        pattern.ExaminerAnswer = FeatureAnswer.NoMatch;
        var o = Grade(photos, f);
        Assert.Equal(PhotoMatchResult.No, o.PhotoMatch);
        Assert.NotEqual(Core.Grading.Grade.G10, o.Grade);

        // Declared as the game it was worn in: the match photos contradict it, grade 2.
        var declared = GradeEngine.Evaluate(Answers(true) with { DeclaredGame = InvestigationRunner.EventLabel(photos[0].Sighting!.SourceImage!) },
            InvestigationRunner.ScoreGames(photos, f, washed: true, humanDecisions: true));
        Assert.Equal(Core.Grading.Grade.G2, declared.Grade);
    }
}
