using Wornprint.Core.Domain;
using Wornprint.Core.Grading;
using Wornprint.Core.Matching;

namespace Wornprint.Tests;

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
    public void Full_match_unwashed_with_marks_lining_up_is_10_star() =>
        Assert.Equal(Grade.G10Star, G(Answers(), Game(GameMatchLevel.Full, marks: true)));

    [Fact]
    public void Washing_caps_a_full_match_at_10()
    {
        Assert.Equal(Grade.G10, G(Answers(washed: true), Game(GameMatchLevel.Full, marks: true)));
        Assert.Equal(Grade.G10, G(Answers(), Game(GameMatchLevel.Full, marks: false)));
    }

    [Fact]
    public void Alterations_rule_out_10_star_and_10_and_are_listed()
    {
        var o = GradeEngine.Evaluate(Answers(alterations: ["Sleeve patch replaced"]), [Game(GameMatchLevel.Full, marks: true)]);
        Assert.Equal(Grade.G9, o.Grade);
        Assert.Contains(o.Caps, c => c.Contains("cannot score 10★ or 10"));
    }

    [Fact]
    public void Fewer_than_three_photos_is_9() =>
        Assert.Equal(Grade.G9, G(Answers(), Game(GameMatchLevel.SinglePhoto, photos: 2)));

    [Fact]
    public void Match_worn_grades_need_documents()
    {
        Assert.Equal(Grade.G8, G(Answers(wear: WearEvidence.ClearMatchWear, documented: true)));
        Assert.Equal(Grade.G7, G(Answers(washed: true, wear: WearEvidence.SignsOfWear, documented: true)));
        // Without documents a shirt that isn't photo-matched can't score above 5.
        Assert.Equal(Grade.G5, G(Answers(wear: WearEvidence.ClearMatchWear, documented: false)));
    }

    [Fact]
    public void Unwashed_with_only_signs_of_wear_is_not_8() =>
        Assert.Equal(Grade.G5, G(Answers(wear: WearEvidence.SignsOfWear, documented: true)));

    [Fact]
    public void Match_issued_needs_documents_linking_a_game()
    {
        Assert.Equal(Grade.G6, G(Answers(documented: true, linksGame: true)));
        Assert.Equal(Grade.G5, G(Answers(documented: true, linksGame: false)));
    }

    [Fact]
    public void Genuine_but_not_confirmed_player_spec_is_4()
    {
        Assert.Equal(Grade.G4, G(Answers(playerSpec: YesNoCantTell.No)));
        // Borderline: "Can't tell" never satisfies a condition, so the lower grade is given.
        Assert.Equal(Grade.G4, G(Answers(playerSpec: YesNoCantTell.CantTell)));
    }

    [Fact]
    public void Not_genuine_is_1_and_goes_to_review()
    {
        var o = GradeEngine.Evaluate(Answers(genuine: YesNoCantTell.No), [Game(GameMatchLevel.Full, marks: true)]);
        Assert.Equal(Grade.G1, o.Grade);
        Assert.False(o.Passed);
        Assert.True(o.NeedsReview);
    }

    [Fact]
    public void One_detail_that_does_not_fit_caps_the_grade_at_3_whatever_the_photos_say()
    {
        var o = GradeEngine.Evaluate(Answers(failed: [PreCheck.NameAndNumber]), [Game(GameMatchLevel.Full, marks: true)]);
        Assert.Equal(Grade.G3, o.Grade);
        Assert.False(o.Passed);
        Assert.Contains(o.ReviewReasons, r => r.StartsWith("Pre-check answered No"));
        Assert.Equal("Your shirt did not pass. Details were found that don't fit the claimed player.",
            GradeWording.Summary(o, Answers(), "SAKA", "2023/24"));
    }

    [Fact]
    public void Several_details_that_do_not_fit_is_2()
    {
        Assert.Equal(Grade.G2, G(Answers(failed: [PreCheck.NameAndNumber, PreCheck.CompetitionPatches])));
        Assert.Equal(Grade.G2, G(Answers() with { Inconsistencies = ["Wrong sleeve patch"], PreChecks = Answers(failed: [PreCheck.OneOffPrints]).PreChecks }));
    }

    [Fact]
    public void The_declared_game_contradicting_the_shirt_is_2()
    {
        var contradicted = Game(GameMatchLevel.Contradicted);
        var o = GradeEngine.Evaluate(Answers() with { DeclaredGame = contradicted.Game }, [contradicted]);
        Assert.Equal(Grade.G2, o.Grade);
        Assert.Contains(o.ReviewReasons, r => r.Contains("about to be given"));
    }

    [Fact]
    public void A_contradicted_game_the_customer_did_not_claim_does_not_lower_the_grade() =>
        Assert.Equal(Grade.G10Star, G(Answers() with { DeclaredGame = "Something else" },
            Game(GameMatchLevel.Full, marks: true), Game(GameMatchLevel.Contradicted, name: "Spurs v Arsenal")));

    [Fact]
    public void A_shirt_can_be_photo_matched_to_more_than_one_game()
    {
        // Both games are matched; the strongest (a full match) sets the grade, and nothing waits for review.
        var o = GradeEngine.Evaluate(Answers(), [Game(GameMatchLevel.SinglePhoto, name: "Spurs v Arsenal"), Game(GameMatchLevel.Full, marks: true)]);
        Assert.Equal(Grade.G10Star, o.Grade);
        Assert.Equal("Arsenal v Everton", o.MatchedGame!.EventName);
        Assert.DoesNotContain(o.ReviewReasons, r => r.Contains("More than one game"));
        Assert.Equal("Spurs v Arsenal", Assert.Single(o.AlsoMatched!).EventName);
        Assert.Contains(o.Steps, s => s.Contains("Also photo-matched: Spurs v Arsenal"));

        // The declared game is used when it is one of them.
        var d = GradeEngine.Evaluate(Answers() with { DeclaredGame = "Spurs v Arsenal" },
            [Game(GameMatchLevel.Full, marks: true), Game(GameMatchLevel.SinglePhoto, name: "Spurs v Arsenal")]);
        Assert.Equal("Spurs v Arsenal", d.MatchedGame!.EventName);
        Assert.Equal(Grade.G9, d.Grade);
    }

    [Fact]
    public void An_unconfirmed_game_is_graded_but_flagged()
    {
        var o = GradeEngine.Evaluate(Answers(), [Game(GameMatchLevel.Full, marks: true, confirmed: false)]);
        Assert.Equal(Grade.G10Star, o.Grade);
        Assert.True(o.NeedsReview);
    }

    [Fact]
    public void Provenance_that_does_not_fit_goes_to_review() =>
        Assert.True(GradeEngine.Evaluate(Answers() with { ProvenanceFitsEvidence = YesNoCantTell.No }, []).NeedsReview);


    [Fact]
    public void Unconfirmed_caption_goes_to_review_unless_the_examiner_declares_the_game_and_its_date()
    {
        var game = Game(GameMatchLevel.Full, marks: true, confirmed: false);
        Assert.Contains(GradeEngine.Evaluate(Answers(), [game]).ReviewReasons, r => r.Contains("can't be confirmed from the captions"));

        var declared = GradeEngine.Evaluate(Answers() with { DeclaredGame = game.Game, DeclaredGameDate = "2024-05-19" }, [game]);
        Assert.DoesNotContain(declared.ReviewReasons, r => r.Contains("can't be confirmed"));
        Assert.Contains(declared.Steps, s => s.StartsWith("Game and date confirmed by the examiner"));

        // A date without declaring that game (or a game without a date) doesn't confirm it.
        Assert.Contains(GradeEngine.Evaluate(Answers() with { DeclaredGameDate = "2024-05-19" }, [game]).ReviewReasons, r => r.Contains("can't be confirmed"));
        Assert.Contains(GradeEngine.Evaluate(Answers() with { DeclaredGame = game.Game }, [game]).ReviewReasons, r => r.Contains("can't be confirmed"));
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

    [Theory]
    [InlineData(Grade.G1, false)]
    [InlineData(Grade.G3, false)]
    [InlineData(Grade.G4, true)]
    [InlineData(Grade.G10Star, true)]
    public void Passed_is_4_and_above(Grade g, bool passed) => Assert.Equal(passed, Grades.Passed(g));

    [Fact]
    public void Grade_labels_are_whole_numbers_and_10_star() =>
        Assert.Equal(["1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "10★"], Enum.GetValues<Grade>().Select(Grades.Label));

    [Fact]
    public void Fixed_sentences_fill_only_the_placeholders()
    {
        var star = GradeEngine.Evaluate(Answers(), [Game(GameMatchLevel.Full, marks: true)]);
        Assert.Equal("Your shirt has been photo-matched to Arsenal v Everton on 19 May 2024 in 3 match photos and remains unwashed, with match marks visible in the photos.",
            GradeWording.Summary(star, Answers(), "SAKA", "2023/24"));

        var single = GradeEngine.Evaluate(Answers(), [Game(GameMatchLevel.SinglePhoto, photos: 1)]);
        Assert.Equal("Your shirt has been photo-matched to Arsenal v Everton on 19 May 2024 in 1 match photo, with nothing contradicting it.",
            GradeWording.Summary(single, Answers(), "SAKA", "2023/24"));

        var spec = GradeEngine.Evaluate(Answers(), []);
        Assert.Equal("Your shirt is a confirmed player-spec shirt for SAKA, 2023/24.", GradeWording.Summary(spec, Answers(), "SAKA", "2023/24"));

        var issued = Answers(documented: true, linksGame: true);
        Assert.Equal("Your shirt is a match-issued shirt prepared for Arsenal v Everton, confirmed by documented provenance, with no evidence it was worn.",
            GradeWording.Summary(GradeEngine.Evaluate(issued, []), issued, "SAKA", "2023/24"));
    }

    [Fact]
    public void Signature_lines_are_fixed()
    {
        Assert.Equal("This shirt carries a signature, which was not authenticated.", GradeWording.SignatureLine(SignatureResult.NotChecked, null));
        Assert.Equal("The signature has been authenticated as Authentic – photo-matched by Sam Jones.",
            GradeWording.SignatureLine(SignatureResult.AuthenticPhotoMatched, "Sam Jones"));
        Assert.Null(GradeWording.SignatureLine(SignatureResult.NoSignature, null));
    }
}
