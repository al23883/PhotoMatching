using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Grading;
using Veriworn.Services.Matching;

namespace Veriworn.Tests;

/// <summary>Grading spec sections 1, 6 and 8: the grade table, its caps, the fixed wording and the review triggers.</summary>
public class GradeEngineTests
{
    private static GradingAnswers Answers(bool washed = false, WearEvidence wear = WearEvidence.None,
        YesNoCantTell playerSpec = YesNoCantTell.Yes, YesNoCantTell genuine = YesNoCantTell.Yes,
        bool documented = false, bool linksGame = false, string[]? alterations = null, PreCheck[]? failed = null) => new()
    {
        PreChecks = Enum.GetValues<PreCheck>().ToDictionary(p => p, p => failed?.Contains(p) == true ? YesNoCantTell.No : YesNoCantTell.Yes),
        Washed = washed,
        Wear = wear,
        PlayerSpec = playerSpec,
        Genuine = genuine,
        ProvenanceDocuments = documented ? [ProvenanceDocument.Letter] : [],
        ProvenanceLinksGame = linksGame,
        ProvenanceGame = linksGame ? "Arsenal v Everton" : null,
        Alterations = [.. alterations ?? []],
        // The answers every grade needs, so each test only sets what it is about.
        Size = "M", GameKnown = false, Competition = "Premier League", Signed = false,
        NoProvenanceDocuments = !documented, ProvenanceFitsEvidence = YesNoCantTell.Yes,
    };

    private static GameScore Game(GameMatchLevel level, bool marks = false, bool confirmed = true, string name = "Arsenal v Everton", int photos = 3) =>
        new($"{name} (2024-05-19)", MatchVerdict.Match, 4, photos, 0, 4, [], "", level, confirmed, marks, 2,
            EventName: name, EventDate: new DateOnly(2024, 5, 19));

    private static Grade? G(GradingAnswers a, params GameScore[] games) => GradeEngine.Evaluate(a, games).Grade;

    [Fact]
    public void Three_or_more_match_images_unwashed_is_10_star_Iconic()
    {
        // Match marks lining up are no longer needed: 3+ images and unwashed is enough.
        Assert.Equal(Grade.Iconic, G(Answers(), Game(GameMatchLevel.Full, marks: false)));
        Assert.Equal(Grade.Iconic, G(Answers(), Game(GameMatchLevel.Full, marks: true)));
    }

    [Fact]
    public void One_or_two_match_images_unwashed_is_10_Proven()
    {
        Assert.Equal(Grade.Proven, G(Answers(), Game(GameMatchLevel.SinglePhoto, photos: 2)));
        Assert.Equal(Grade.Proven, G(Answers(), Game(GameMatchLevel.SinglePhoto, photos: 1)));
    }

    [Fact]
    public void Photo_matched_but_washed_is_9_Matched()
    {
        Assert.Equal(Grade.Matched, G(Answers(washed: true), Game(GameMatchLevel.Full)));
        Assert.Equal(Grade.Matched, G(Answers(washed: true), Game(GameMatchLevel.SinglePhoto, photos: 1)));
    }

    [Fact]
    public void Alterations_rule_out_10_star_and_10_and_are_listed()
    {
        var o = GradeEngine.Evaluate(Answers(alterations: ["Sleeve patch replaced"]), [Game(GameMatchLevel.Full)]);
        Assert.Equal(Grade.Matched, o.Grade);
        Assert.Contains(o.Caps, c => c.StartsWith("Alterations after the match"));
    }

    [Fact]
    public void No_photo_match_but_made_for_the_player_or_a_named_game_is_8_Issued()
    {
        Assert.Equal(Grade.Issued, G(Answers()));
        Assert.Equal(Grade.Issued, G(Answers(playerSpec: YesNoCantTell.No, documented: true, linksGame: true)));
        // Wear and documents alone don't prove a player or match link.
        Assert.Equal(Grade.Authentic, G(Answers(playerSpec: YesNoCantTell.No, wear: WearEvidence.ClearMatchWear, documented: true)));
    }

    [Fact]
    public void Genuine_with_no_player_or_match_link_is_Authentic()
    {
        Assert.Equal(Grade.Authentic, G(Answers(playerSpec: YesNoCantTell.No)));
        // Borderline: "Can't tell" never satisfies a condition, so the lower grade is given.
        Assert.Equal(Grade.Authentic, G(Answers(playerSpec: YesNoCantTell.CantTell)));
    }

    [Fact]
    public void Not_genuine_fails_with_no_grade_and_goes_to_review()
    {
        var o = GradeEngine.Evaluate(Answers(genuine: YesNoCantTell.No), [Game(GameMatchLevel.Full)]);
        Assert.Null(o.Grade);
        Assert.True(o.Failed);
        Assert.False(o.Passed);
        Assert.True(o.NeedsReview);
    }

    [Fact]
    public void A_detail_that_does_not_fit_fails_the_shirt_whatever_the_photos_say()
    {
        var o = GradeEngine.Evaluate(Answers(failed: [PreCheck.NameAndNumber]), [Game(GameMatchLevel.Full)]);
        Assert.Null(o.Grade);
        Assert.True(o.Failed);
        Assert.Contains(o.ReviewReasons, r => r.StartsWith("Pre-check answered No"));
        Assert.Equal("Your shirt did not pass authentication. Details were found that don't fit the claimed player, so no grade is given.",
            GradeWording.Summary(o, Answers(), "SAKA", "2023/24"));
        Assert.True(GradeEngine.Evaluate(Answers() with { Inconsistencies = ["Wrong sleeve patch"] }, []).Failed);
    }

    [Fact]
    public void The_declared_game_contradicting_the_shirt_fails_it()
    {
        var contradicted = Game(GameMatchLevel.Contradicted);
        var o = GradeEngine.Evaluate(Answers() with { DeclaredGame = contradicted.Game }, [contradicted]);
        Assert.True(o.Failed);
        Assert.Null(o.Grade);
        Assert.Contains(o.ReviewReasons, r => r.Contains("about to fail"));
    }

    [Fact]
    public void A_photo_match_in_another_game_beats_a_declared_game_that_does_not_fit()
    {
        var declared = Game(GameMatchLevel.Contradicted, name: "Spurs v Arsenal");
        var o = GradeEngine.Evaluate(Answers() with { DeclaredGame = declared.Game }, [declared, Game(GameMatchLevel.SinglePhoto, photos: 1)]);
        Assert.False(o.Failed);
        Assert.Equal(Grade.Proven, o.Grade);
        Assert.Empty(o.DoesNotFit);
        Assert.Contains(o.ReviewReasons, r => r.Contains("Check which game the customer means"));
    }

    [Fact]
    public void A_match_waiting_in_another_game_holds_off_the_fail()
    {
        var declared = Game(GameMatchLevel.Contradicted, name: "Spurs v Arsenal") with { ContradictingComparisonIds = [1, 2] };
        var other = Game(GameMatchLevel.None, photos: 0) with { AiSuggestedMatches = 1 };
        var o = GradeEngine.Evaluate(Answers() with { DeclaredGame = declared.Game }, [declared, other]);
        Assert.False(o.Failed);
        Assert.Equal(Grade.Issued, o.Grade);
        Assert.Contains(o.ReviewReasons, r => r.Contains("Arsenal v Everton") && r.Contains("waiting for you to confirm"));
    }

    [Fact]
    public void A_contradicted_game_the_customer_did_not_claim_does_not_lower_the_grade() =>
        Assert.Equal(Grade.Iconic, G(Answers() with { DeclaredGame = "Something else" },
            Game(GameMatchLevel.Full), Game(GameMatchLevel.Contradicted, name: "Spurs v Arsenal")));

    [Fact]
    public void A_shirt_can_be_photo_matched_to_more_than_one_game()
    {
        // Both games are matched; the strongest (a full match) sets the grade, and nothing waits for review.
        var o = GradeEngine.Evaluate(Answers(), [Game(GameMatchLevel.SinglePhoto, name: "Spurs v Arsenal"), Game(GameMatchLevel.Full)]);
        Assert.Equal(Grade.Iconic, o.Grade);
        Assert.Equal("Arsenal v Everton", o.MatchedGame!.EventName);
        Assert.DoesNotContain(o.ReviewReasons, r => r.Contains("More than one game"));
        Assert.Equal("Spurs v Arsenal", Assert.Single(o.AlsoMatched!).EventName);
        Assert.Contains(o.Steps, s => s.Contains("Also photo-matched: Spurs v Arsenal"));

        // The declared game is used when it is one of them.
        var d = GradeEngine.Evaluate(Answers() with { DeclaredGame = "Spurs v Arsenal" },
            [Game(GameMatchLevel.Full), Game(GameMatchLevel.SinglePhoto, name: "Spurs v Arsenal")]);
        Assert.Equal("Spurs v Arsenal", d.MatchedGame!.EventName);
        Assert.Equal(Grade.Proven, d.Grade);
    }

    [Fact]
    public void An_unconfirmed_game_is_graded_but_flagged()
    {
        var o = GradeEngine.Evaluate(Answers(), [Game(GameMatchLevel.Full, marks: true, confirmed: false)]);
        Assert.Equal(Grade.Iconic, o.Grade);
        Assert.True(o.NeedsReview);
    }

    [Fact]
    public void Provenance_that_does_not_fit_goes_to_review() =>
        Assert.True(GradeEngine.Evaluate(Answers() with { ProvenanceFitsEvidence = YesNoCantTell.No }, []).NeedsReview);


    [Fact]
    public void A_game_the_photos_do_not_name_goes_to_review_unless_the_examiner_declares_it()
    {
        var game = Game(GameMatchLevel.Full, marks: true, confirmed: false);
        Assert.Contains(GradeEngine.Evaluate(Answers(), [game]).ReviewReasons, r => r.Contains("don't name their game"));

        // Declaring the game is enough: no date is needed.
        var declared = GradeEngine.Evaluate(Answers() with { DeclaredGame = game.Game }, [game]);
        Assert.DoesNotContain(declared.ReviewReasons, r => r.Contains("don't name their game"));
        Assert.Contains(declared.Steps, s => s.StartsWith("Game confirmed by the examiner"));
    }

    [Fact]
    public void The_summary_leaves_the_date_out_when_it_is_not_known()
    {
        var o = GradeEngine.Evaluate(Answers(), [Game(GameMatchLevel.Full, marks: true) with { EventDate = null }]);
        var text = GradeWording.Summary(o, Answers(), "Saka", "2023/24");
        Assert.DoesNotContain("date", text);
        Assert.Contains(" in 3 match images", text);
        Assert.DoesNotContain(" on ", text);
    }

    [Fact]
    public void Missing_answers_mean_no_grade()
    {
        var o = GradeEngine.Evaluate(new GradingAnswers(), [Game(GameMatchLevel.Full, marks: true)]);
        Assert.Null(o.Grade);
        Assert.Contains("Washed or unwashed", o.Missing);
        // Size, game known, competition, washed, wear, genuine, player spec, provenance documents, whether they fit and
        // whether the shirt is signed;
        // the 7 pre-checks only when they are required.
        Assert.Equal(GradeEngine.PreChecksRequired ? 17 : 10, o.Missing.Count);
        Assert.Contains("Whether the game is known", o.Missing);
        Assert.Contains("Competition", o.Missing);
    }

    [Fact]
    public void Unanswered_pre_checks_do_not_hold_the_grade_while_a_person_does_them()
    {
        if (GradeEngine.PreChecksRequired) return;
        var o = GradeEngine.Evaluate(Answers() with { PreChecks = [] }, [Game(GameMatchLevel.Full, marks: true)]);
        Assert.NotNull(o.Grade);
        Assert.DoesNotContain(o.Missing, m => m.StartsWith("Pre-check"));
    }

    [Fact]
    public void Undecided_genuineness_is_left_to_a_human()
    {
        var o = GradeEngine.Evaluate(Answers(playerSpec: YesNoCantTell.No, genuine: YesNoCantTell.CantTell), []);
        Assert.Null(o.Grade);
        Assert.True(o.NeedsReview);
    }

    [Fact]
    public void Grade_labels_and_names_follow_the_scale()
    {
        Assert.Equal(["10★", "10", "9", "8", "AUTHENTIC"], Grades.Scale.Select(Grades.Label));
        Assert.Equal(["Iconic", "Proven", "Matched", "Issued", "Shirt"], Grades.Scale.Select(Grades.Name));
        Assert.Equal("10★ Iconic", Grades.Full(Grade.Iconic));
        Assert.Equal("Authentic · Shirt", Grades.Full(Grade.Authentic));
    }

    [Theory]
    [InlineData(11, Grade.Iconic)]
    [InlineData(10, Grade.Proven)]
    [InlineData(9, Grade.Matched)]
    [InlineData(7, Grade.Issued)]
    [InlineData(5, Grade.Issued)]
    [InlineData(4, Grade.Authentic)]
    [InlineData(3, null)]
    public void Old_stored_grades_read_as_the_nearest_new_grade(int stored, Grade? now) => Assert.Equal(now, Grades.FromStored(stored));

    [Fact]
    public void Fixed_sentences_fill_only_the_placeholders()
    {
        var star = GradeEngine.Evaluate(Answers(), [Game(GameMatchLevel.Full)]);
        Assert.Equal("Your shirt has been photo-matched to Arsenal v Everton on 19 May 2024 in 3 match images and remains unwashed.",
            GradeWording.Summary(star, Answers(), "SAKA", "2023/24"));
        Assert.Equal("Photo-matched in 3 images · Unwashed", GradeWording.GradeSummary(star, Answers()));

        var single = GradeEngine.Evaluate(Answers(), [Game(GameMatchLevel.SinglePhoto, photos: 1)]);
        Assert.Equal("Your shirt has been photo-matched to Arsenal v Everton on 19 May 2024 in 1 match image and remains unwashed.",
            GradeWording.Summary(single, Answers(), "SAKA", "2023/24"));

        var spec = GradeEngine.Evaluate(Answers(), []);
        Assert.Equal("Your shirt was made for SAKA, 2023/24. It hasn't been proven worn.", GradeWording.Summary(spec, Answers(), "SAKA", "2023/24"));

        var issued = Answers(playerSpec: YesNoCantTell.No, documented: true, linksGame: true);
        Assert.Equal("Your shirt is a match-issued shirt prepared for Arsenal v Everton, confirmed by documented provenance. It hasn't been proven worn.",
            GradeWording.Summary(GradeEngine.Evaluate(issued, []), issued, "SAKA", "2023/24"));
        Assert.Equal("Match issued · Not photo-matched", GradeWording.GradeSummary(GradeEngine.Evaluate(issued, []), issued));
    }

    [Fact]
    public void Signature_only_check_grades_the_signature_and_not_the_shirt()
    {
        var a = new GradingAnswers { Service = ReportService.SignatureOnly, Size = "L", Signed = true,
            SignatureResult = SignatureResult.Authentic, SignatureAuthenticator = "Sam Jones" };
        var o = GradeEngine.Evaluate(a, []);
        Assert.Null(o.Grade);
        Assert.True(o.SignaturePassed);
        Assert.True(o.Passed);
        Assert.Empty(o.Missing);

        var failed = GradeEngine.Evaluate(a with { SignatureResult = SignatureResult.NotAuthentic }, []);
        Assert.True(failed.Failed);
        Assert.False(failed.Passed);

        Assert.Contains("Signature authenticator's name", GradeEngine.Evaluate(a with { SignatureAuthenticator = null }, []).Missing);
    }

    [Fact]
    public void Signature_lines_are_fixed()
    {
        Assert.Equal("This shirt carries a signature, which was not authenticated.", GradeWording.SignatureLine(SignatureResult.NotChecked, null));
        Assert.Equal("The signature has been graded Authentic by Sam Jones: it is photo-matched to the player signing this shirt.",
            GradeWording.SignatureLine(SignatureResult.AuthenticPhotoMatched, "Sam Jones"));
        Assert.Equal("Authentic", GradeWording.SignatureLabel(SignatureResult.AuthenticPhotoMatched));
        Assert.Null(GradeWording.SignatureLine(SignatureResult.NoSignature, null));
    }
}
