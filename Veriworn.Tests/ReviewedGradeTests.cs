using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Grading;
using Veriworn.Services.Investigations;

namespace Veriworn.Tests;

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
        Size = "M", GameKnown = false, Competition = "Premier League", NoProvenanceDocuments = true, ProvenanceFitsEvidence = YesNoCantTell.Yes, Signed = false,
    };

    private static GradeOutcome Grade(IEnumerable<Comparison> photos, Dictionary<int, ShirtFeature> features, bool washed = true,
        params string[] excludedGames)
    {
        var used = photos.Where(c => !excludedGames.Contains(InvestigationRunner.EventLabel(c.Sighting!.SourceImage!))).ToList();
        return GradeEngine.Evaluate(Answers(washed), InvestigationRunner.ScoreGames(used, features, washed: washed, humanDecisions: true));
    }

    [Fact]
    public void Three_confirmed_photos_of_one_game_washed_make_a_9_Matched()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).ToList();
        var o = Grade(photos, f);
        Assert.Equal(Veriworn.Core.Enum.Grade.Matched, o.Grade);
        Assert.Equal(PhotoMatchResult.ThreePhotos, o.PhotoMatch);
        Assert.Equal("Your shirt has been photo-matched to Arsenal v Everton on 19 May 2024 in 3 match images. It has since been washed.",
            GradeWording.Summary(o, Answers(true), "Saka", "2023-24"));
    }

    [Fact]
    public void Three_confirmed_photos_unwashed_make_a_10_star_Iconic()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).ToList();
        var o = Grade(photos, f, washed: false);
        Assert.Equal(Veriworn.Core.Enum.Grade.Iconic, o.Grade);
        Assert.Equal("Your shirt has been photo-matched to Arsenal v Everton on 19 May 2024 in 3 match images and remains unwashed.",
            GradeWording.Summary(o, Answers(false), "Saka", "2023-24"));
    }

    [Theory]
    [InlineData(1, "1 match image")]
    [InlineData(2, "2 match images")]
    public void One_or_two_confirmed_photos_unwashed_make_a_10_Proven(int count, string words)
    {
        var f = Features();
        var o = Grade(Enumerable.Range(0, count).Select(_ => Photo(f, ReviewStatus.Confirmed)), f, washed: false);
        Assert.Equal(Veriworn.Core.Enum.Grade.Proven, o.Grade);
        Assert.Equal($"Your shirt has been photo-matched to Arsenal v Everton on 19 May 2024 in {words} and remains unwashed.",
            GradeWording.Summary(o, Answers(false), "Saka", "2023-24"));
    }

    [Fact]
    public void Rejecting_photos_lowers_the_grade_step_by_step()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).ToList();
        Assert.Equal(Veriworn.Core.Enum.Grade.Iconic, Grade(photos, f, washed: false).Grade);

        photos[0].Review = ReviewStatus.Rejected;
        Assert.Equal(Veriworn.Core.Enum.Grade.Proven, Grade(photos, f, washed: false).Grade);

        photos[1].Review = ReviewStatus.Rejected;
        photos[2].Review = ReviewStatus.Rejected;
        var none = Grade(photos, f);
        Assert.Equal(PhotoMatchResult.No, none.PhotoMatch);
        Assert.Equal(Veriworn.Core.Enum.Grade.Issued, none.Grade);   // player issue, no photo match
    }

    [Fact]
    public void Unreviewed_unclear_photos_do_not_count_until_the_examiner_confirms_them()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f)).ToList();
        Assert.Equal(Veriworn.Core.Enum.Grade.Issued, Grade(photos, f).Grade);
    }

    [Fact]
    public void Excluding_the_matched_game_takes_its_photo_match_away_and_including_it_brings_it_back()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).ToList();
        var label = InvestigationRunner.EventLabel(photos[0].Sighting!.SourceImage!);
        Assert.Equal(Veriworn.Core.Enum.Grade.Issued, Grade(photos, f, true, label).Grade);
        Assert.Equal(Veriworn.Core.Enum.Grade.Matched, Grade(photos, f).Grade);
    }

    [Fact]
    public void Excluding_a_second_game_leaves_one_game_to_grade()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed))
            .Append(Photo(f, ReviewStatus.Confirmed, game: "Chelsea v Spurs")).ToList();
        // Two games qualify: both are matched, and the stronger (3 confirmed photos) sets the grade.
        var both = Grade(photos, f);
        Assert.Equal(Veriworn.Core.Enum.Grade.Matched, both.Grade);
        Assert.Equal(Game, both.MatchedGame!.EventName);

        var other = InvestigationRunner.EventLabel(photos[^1].Sighting!.SourceImage!);
        Assert.Equal(Veriworn.Core.Enum.Grade.Matched, Grade(photos, f, true, other).Grade);
    }

    [Fact]
    public void Each_confirmed_photo_counts_separately_even_near_identical_shots()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).ToList();
        foreach (var p in photos) p.Sighting!.SourceImage!.PictureHash = 0x0F0F0F0F0F0F0F0FL;
        Assert.Equal(Veriworn.Core.Enum.Grade.Iconic, Grade(photos, f, washed: false).Grade);
    }

    [Fact]
    public void Ten_star_no_longer_needs_a_match_mark_to_line_up()
    {
        var f = Features();
        var photos = new[] { Photo(f, ReviewStatus.Confirmed, mudLinesUp: true), Photo(f, ReviewStatus.Confirmed), Photo(f, ReviewStatus.Confirmed) };
        Assert.Equal(Veriworn.Core.Enum.Grade.Iconic, Grade(photos, f, washed: false).Grade);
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
        Assert.Equal(Veriworn.Core.Enum.Grade.Issued, o.Grade);

        photos[0].Review = ReviewStatus.Confirmed;
        Assert.Equal(Veriworn.Core.Enum.Grade.Proven, Grade(photos, f, washed: false).Grade);
    }

    [Fact]
    public void An_AI_contradiction_in_a_photo_not_confirmed_does_not_count()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).Append(Clear(f, FindingResult.Inconsistent)).ToList();
        // Only confirmed photos count: the AI's clear mismatch in a photo nobody confirmed doesn't rule the game out.
        Assert.Equal(Veriworn.Core.Enum.Grade.Matched, Grade(photos, f).Grade);
    }

    [Fact]
    public void Only_confirmed_photos_count_towards_the_photo_match()
    {
        var f = Features();
        f.Add(++_id, new ShirtFeature { Id = _id, Area = FeatureArea.CrestPlacement, Permanence = Permanence.Permanent });
        var photo = Clear(f, FindingResult.Consistent);
        // Clear matching details, but nobody has confirmed the game: no photo match.
        Assert.Equal(PhotoMatchResult.No, Grade([photo], f).PhotoMatch);
        // Confirmed on the results page: it counts.
        photo.Review = ReviewStatus.Confirmed;
        Assert.Equal(Veriworn.Core.Enum.Grade.Matched, Grade([photo], f).Grade);
    }

    [Fact]
    public void A_photo_the_examiner_says_does_not_fit_is_another_shirt_once_a_photo_is_confirmed()
    {
        var f = Features();
        var photos = Enumerable.Range(0, 3).Select(_ => Photo(f, ReviewStatus.Confirmed)).Append(NoMatchOnPattern(f)).ToList();
        var o = Grade(photos, f);
        Assert.Equal(PhotoMatchResult.ThreePhotos, o.PhotoMatch);
        Assert.Equal(Veriworn.Core.Enum.Grade.Matched, o.Grade);
        Assert.Contains(o.Steps, s => s.Contains("looks like a different shirt"));

        // The same when the game is the one the customer declared: the shirt doesn't fail.
        Assert.False(Declared(photos, f).Failed);
    }

    [Fact]
    public void One_photo_that_does_not_fit_never_fails_the_declared_game()
    {
        var f = Features();
        var o = Declared([NoMatchOnPattern(f), Photo(f)], f);
        Assert.False(o.Failed);
        Assert.Equal(Veriworn.Core.Enum.Grade.Issued, o.Grade);   // no photo match, but no fail either
    }

    [Fact]
    public void Two_photos_that_do_not_fit_fail_the_declared_game_when_nothing_matches()
    {
        var f = Features();
        var o = Declared([NoMatchOnPattern(f), NoMatchOnPattern(f)], f);
        Assert.True(o.Failed);
        Assert.Null(o.Grade);
    }

    [Fact]
    public void A_match_waiting_to_be_confirmed_holds_off_the_fail()
    {
        var f = Features();
        // Washed, so the mud mark does not count: a rip gives the AI its second matching feature.
        f.Add(++_id, new ShirtFeature { Id = _id, Area = FeatureArea.RipsPullsAndHoles, Permanence = Permanence.Permanent });
        var o = Declared([Clear(f, FindingResult.Consistent), NoMatchOnPattern(f), NoMatchOnPattern(f)], f);
        Assert.False(o.Failed);
        Assert.Contains(o.ReviewReasons, r => r.Contains("waiting for you to confirm"));
    }

    /// <summary>A photo where the examiner set the fabric pattern to No match.</summary>
    private static Comparison NoMatchOnPattern(Dictionary<int, ShirtFeature> f)
    {
        var photo = Clear(f, FindingResult.Inconsistent);
        photo.Findings.Single(x => f[x.ShirtFeatureId!.Value].Area == FeatureArea.FabricPattern).ExaminerAnswer = FeatureAnswer.NoMatch;
        return photo;
    }

    /// <summary>The grade when the photos' game is the one the customer declared.</summary>
    private static GradeOutcome Declared(IReadOnlyList<Comparison> photos, Dictionary<int, ShirtFeature> f) =>
        GradeEngine.Evaluate(Answers(true) with { DeclaredGame = InvestigationRunner.EventLabel(photos[0].Sighting!.SourceImage!) },
            InvestigationRunner.ScoreGames(photos, f, washed: true, humanDecisions: true));
}
