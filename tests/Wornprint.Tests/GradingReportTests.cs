using Wornprint.Core.Domain;
using Wornprint.Core.Grading;
using Wornprint.Core.Matching;

namespace Wornprint.Tests;

/// <summary>Grading spec section 5: the fixed report layout and the writing rules.</summary>
public class GradingReportTests
{
    private static readonly string[] FieldOrder =
    [
        "Grade", "Signature", "Result", "Photo match", "Match worn", "Washed", "Provenance", "Alterations", "Player",
        "Club or country", "Season", "Kit", "Sleeve", "Manufacturer", "Size", "Name and number on back", "Competition",
        "Matched game", "Match date", "Games checked", "Report reference", "Verify online", "Authenticated by", "Date issued",
    ];

    private static int _id = 40_000;

    private static ShirtFeature Feature(FeatureArea area, int refImage = 1, string refBox = "400,300,50,50") =>
        new() { Id = ++_id, Area = area, Category = FeatureCategory.Other, Permanence = Permanence.Permanent, RefImageId = refImage, RefBox = refBox };

    private static Shirt Shirt() => new()
    {
        Id = 1, Title = "Saka home", Club = "Arsenal", Season = "2023/24", KitType = "Home", PlayerName = "Bukayo Saka",
        NameOnBack = "SAKA", SquadNumber = "7", SleeveLength = "Short", Manufacturer = "adidas",
    };

    private static GradingAnswers Answers(bool washed = false, PreCheck[]? failed = null) => new()
    {
        PreChecks = Enum.GetValues<PreCheck>().ToDictionary(p => p, p => failed?.Contains(p) == true ? YesNoCantTell.No : YesNoCantTell.Yes),
        Washed = washed, Wear = WearEvidence.ClearMatchWear, PlayerSpec = YesNoCantTell.Yes, Genuine = YesNoCantTell.Yes,
        Size = "M", Competition = "Premier League",
    };

    private static Comparison Photo(int id, string game, long? hash, params (ShirtFeature F, FindingResult R, string C, string Obs)[] findings) => new()
    {
        Id = id,
        Sighting = new Sighting
        {
            ShirtBox = "300,200,300,500",
            SourceImage = new SourceImage { Id = 100 + id, EventName = game, EventDate = new DateOnly(2024, 5, 19), PictureHash = hash, Credit = "Getty Images" },
        },
        Findings = findings.Select(f => new FeatureFinding { ShirtFeatureId = f.F.Id, Result = f.R, Certainty = f.C, Observation = f.Obs, MatchBox = "450,350,40,40" }).ToList(),
    };

    private static GradingReport Build(Shirt shirt, GradingAnswers answers, List<Comparison> comparisons, List<ShirtFeature> features)
    {
        var byId = features.ToDictionary(f => f.Id);
        var games = comparisons.GroupBy(c => c.Sighting!.SourceImage!.EventName!)
            .Select(g => GameScorer.Score($"{g.Key} (2024-05-19)", g.Select(c => new GamePhoto(c.Id, ReviewStatus.Unreviewed,
                c.Findings.Select(f => new ScoredFinding(byId[f.ShirtFeatureId!.Value], f.Result, f.Certainty, f.Observation)).ToList(),
                c.Sighting!.SourceImage!.PictureHash)).ToList(), g.Key, new DateOnly(2024, 5, 19), washed: answers.Washed))
            .ToList();
        var outcome = GradeEngine.Evaluate(answers, games);
        return GradingReportBuilder.Build(new GradingReportInput(shirt, answers, outcome, games, comparisons, byId, 240,
            "TM-000055", "Sam Jones, Head of Authentication", new DateTime(2026, 12, 10), "https://example.test/verify/TM-000055"));
    }

    private static (List<Comparison>, List<ShirtFeature>) FullMatch()
    {
        var crest = Feature(FeatureArea.CrestPlacement);
        var sponsor = Feature(FeatureArea.FrontSponsorPlacement);
        var name = Feature(FeatureArea.NameAndNumberPrint, refImage: 2);
        var sleeve = Feature(FeatureArea.SleeveSponsorAndPatchPlacement);
        var mud = Feature(FeatureArea.MudAndStains);
        var ok = FindingResult.Consistent;
        return ([
            Photo(1, "Arsenal v Everton", null, (crest, ok, "High", ""), (sponsor, ok, "High", ""), (mud, ok, "High", "")),
            Photo(2, "Arsenal v Everton", null, (name, ok, "High", ""), (crest, ok, "Medium", "")),
            Photo(3, "Arsenal v Everton", null, (sleeve, ok, "High", ""), (sponsor, ok, "High", "")),
            Photo(4, "Arsenal v Everton", null, (sleeve, ok, "High", ""), (crest, ok, "High", "")),
        ], [crest, sponsor, name, sleeve, mud]);
    }

    private static IEnumerable<string> AllText(GradingReport r) =>
        new[] { r.Sentence, r.EvidenceIntro, r.SignatureLine ?? "" }
            .Concat(r.KeyEvidence).Concat(r.ProvenanceNotes).Concat(r.KnownDifferences).Concat(r.HowItWorks)
            .Concat(r.Evidence.SelectMany(e => e.Marks.Select(m => m.Caption)));

    [Fact]
    public void The_summary_box_always_has_the_same_fields_in_the_same_order_and_none_blank()
    {
        var (c, f) = FullMatch();
        var bare = new Shirt { Id = 2, Title = "Unknown" };
        foreach (var r in new[] { Build(Shirt(), Answers(), c, f), Build(bare, new GradingAnswers(), [], []) })
        {
            Assert.Equal(FieldOrder, r.Summary.Select(x => x.Label));
            Assert.All(r.Summary, x => Assert.False(string.IsNullOrWhiteSpace(x.Value)));
        }
        var unknown = Build(bare, new GradingAnswers(), [], []);
        Assert.Equal(GradingReportBuilder.NotConfirmed, unknown.Summary.Single(x => x.Label == "Player").Value);
        Assert.Equal(GradingReportBuilder.NotConfirmed, unknown.Summary.Single(x => x.Label == "Grade").Value);
    }

    [Fact]
    public void A_photo_matched_shirt_shows_at_most_3_matching_photos_with_numbered_captions()
    {
        var (c, f) = FullMatch();
        var r = Build(Shirt(), Answers(), c, f);
        Assert.Equal("10★", r.Grade);
        Assert.Equal(EvidenceKind.Matches, r.EvidenceKind);
        Assert.Equal(3, r.Evidence.Count);
        Assert.Equal(3, r.ImagesLicensed);
        Assert.Equal(240, r.ImagesAnalysed);
        var first = r.Evidence[0];
        Assert.Equal(1, first.ComparisonId); // the photo with the most matching features comes first
        Assert.Equal(["1. Crest placement: matches", "2. Front sponsor placement: matches", "3. Mud and stains: matches"], first.Marks.Select(m => m.Caption));
        Assert.All(r.Evidence.SelectMany(e => e.Marks), m => Assert.True(m.MatchBox is { } b && b.All(v => v is >= 0 and <= 1000)));
        Assert.Equal("Yes (3 photos)", r.Summary.Single(x => x.Label == "Photo match").Value);
        Assert.Equal("Arsenal v Everton", r.Summary.Single(x => x.Label == "Matched game").Value);
        Assert.Equal("19 May 2024", r.Summary.Single(x => x.Label == "Match date").Value);
        Assert.Equal("Yes", r.Summary.Single(x => x.Label == "Match worn").Value);
    }

    [Fact]
    public void Near_identical_burst_shots_are_shown_once()
    {
        var (c, f) = FullMatch();
        c[0].Sighting!.SourceImage!.PictureHash = 0b1111;
        c[3].Sighting!.SourceImage!.PictureHash = 0b1110;
        var r = Build(Shirt(), Answers(), c, f);
        Assert.DoesNotContain(r.Evidence, e => e.ComparisonId == 4);
    }

    [Fact]
    public void A_shirt_that_did_not_pass_shows_why_with_one_photo_when_one_clear_contradiction_is_enough()
    {
        var crest = Feature(FeatureArea.CrestPlacement);
        var name = Feature(FeatureArea.NameAndNumberPrint);
        var comparisons = new List<Comparison>
        {
            Photo(1, "Arsenal v Everton", null, (crest, FindingResult.Consistent, "High", ""),
                (name, FindingResult.Inconsistent, "High", "The target shirt's 7 sits 2 cm lower, I think. Also the name curves.")),
            Photo(2, "Arsenal v Everton", null, (name, FindingResult.Inconsistent, "Medium", "Number spacing differs.")),
        };
        var answers = Answers() with { DeclaredGame = "Arsenal v Everton (2024-05-19)" };
        var r = Build(Shirt(), answers, comparisons, [crest, name]);
        Assert.Equal("2", r.Grade);
        Assert.Equal(EvidenceKind.Contradictions, r.EvidenceKind);
        var photo = Assert.Single(r.Evidence);
        Assert.Equal("1. Name and number print: does not match – your shirt's 7 sits 2 cm lower", photo.Marks.Single().Caption);
        Assert.Contains(r.KeyEvidence, k => k.Contains("do not match your shirt: name and number print"));
    }

    [Fact]
    public void A_shirt_failed_on_pre_checks_shows_no_photos_and_lists_the_checks()
    {
        var r = Build(Shirt(), Answers(failed: [PreCheck.CompetitionPatches]), [], []);
        Assert.Equal("3", r.Grade);
        Assert.Equal(EvidenceKind.None, r.EvidenceKind);
        Assert.StartsWith("No match photos are shown", r.EvidenceIntro);
        Assert.Contains(r.KeyEvidence, k => k.Contains("Competition patches"));
        Assert.Contains(r.KnownDifferences, k => k.Contains("Competition patches"));
    }

    [Fact]
    public void A_passed_shirt_without_a_photo_match_says_none_has_been_found()
    {
        var r = Build(Shirt(), Answers() with { ProvenanceDocuments = [ProvenanceDocument.Letter] }, [], []);
        Assert.Equal("8", r.Grade);
        Assert.Equal(EvidenceKind.None, r.EvidenceKind);
        Assert.Equal("No match photo has been found for your shirt yet.", r.EvidenceIntro);
        Assert.Empty(r.Evidence);
        Assert.Equal(0, r.ImagesLicensed);
    }

    [Fact]
    public void Key_evidence_is_at_most_3_bullets() =>
        Assert.True(Build(Shirt(), Answers(failed: [PreCheck.ClubOrCountry, PreCheck.SeasonAndKit, PreCheck.NameAndNumber, PreCheck.OneOffPrints]), [], [])
            .KeyEvidence.Count <= GradingReportBuilder.MaxKeyEvidence);

    [Fact]
    public void Every_report_follows_the_writing_rules()
    {
        var (c, f) = FullMatch();
        var notes = Answers() with
        {
            ProvenanceNotes = "I think the reference shirt came from the kit man. My confidence is 90%.",
            Alterations = ["The target's sleeve patch was replaced"],
        };
        foreach (var r in new[] { Build(Shirt(), notes, c, f), Build(Shirt(), notes with { Washed = true }, [], []) })
            Assert.All(AllText(r), t => Assert.Empty(GradingReportBuilder.WritingProblems(t)));
    }

    [Fact]
    public void How_it_works_is_the_same_on_every_report()
    {
        var (c, f) = FullMatch();
        Assert.Equal(Build(Shirt(), Answers(), c, f).HowItWorks, Build(new Shirt(), new GradingAnswers(), [], []).HowItWorks);
        Assert.InRange(GradingReportBuilder.HowItWorks.Count, 3, 4);
    }

    [Fact]
    public void Circles_are_moved_into_the_crop()
    {
        var crop = GradingReportBuilder.Crop([[400, 300, 100, 100]], null);
        Assert.Equal([340, 240, 220, 220], crop);
        Assert.Equal([273, 273, 455, 455], GradingReportBuilder.Within([400, 300, 100, 100], crop));
        Assert.Equal([0, 0, 1000, 1000], GradingReportBuilder.Crop([], null));
    }
}

public class ReportWordingTests
{
    [Theory]
    [InlineData("I think the reference shirt came from the kit man, 90% sure.", "Your shirt came from the kit man.")]
    [InlineData("bought at auction in 2019", "Bought at auction in 2019.")]
    [InlineData("The target's collar is 80/100 intact", "Your shirt's collar is intact.")]
    public void Outside_text_is_put_into_the_report_wording(string input, string expected) =>
        Assert.Equal(expected, GradingReportBuilder.Sentence(input));
}

/// <summary>Spec section 1: the signature add-on and the quick opinion.</summary>
public class SignatureAndQuickOpinionTests
{
    private static Shirt Shirt() => new() { Id = 1, Title = "Saka", PlayerName = "Bukayo Saka", Season = "2023/24", Club = "Arsenal" };

    private static GradingAnswers Graded() => new()
    {
        PreChecks = Enum.GetValues<PreCheck>().ToDictionary(p => p, _ => YesNoCantTell.Yes),
        Washed = false, Wear = WearEvidence.ClearMatchWear, PlayerSpec = YesNoCantTell.Yes, Genuine = YesNoCantTell.Yes,
        ProvenanceDocuments = [ProvenanceDocument.Letter],
    };

    private static GradingReport Build(GradingAnswers a) =>
        GradingReportBuilder.Build(new GradingReportInput(Shirt(), a, GradeEngine.Evaluate(a, []), [], [],
            new Dictionary<int, ShirtFeature>(), 0, "TM-000055", "Sam Jones, Head of Authentication", new DateTime(2026, 12, 10), null));

    private static string Field(GradingReport r, string label) => r.Summary.Single(f => f.Label == label).Value;

    [Theory]
    [InlineData(SignatureResult.AuthenticPhotoMatched)]
    [InlineData(SignatureResult.Authentic)]
    [InlineData(SignatureResult.Inconclusive)]
    [InlineData(SignatureResult.NotAuthentic)]
    public void A_signature_never_changes_the_grade(SignatureResult result)
    {
        var plain = GradeEngine.Evaluate(Graded(), []);
        var signed = GradeEngine.Evaluate(Graded() with { Signed = true, SignatureAddOn = true, SignatureResult = result, SignatureAuthenticator = "Jo Lee" }, []);
        Assert.Equal(plain.Grade, signed.Grade);
    }

    [Fact]
    public void The_signature_result_sits_beside_the_grade_with_its_own_line()
    {
        var r = Build(Graded() with { Signed = true, SignatureAddOn = true, SignatureResult = SignatureResult.Authentic, SignatureAuthenticator = "Jo Lee, Signature Authenticator" });
        Assert.Equal("Grade 8 · Signature: Authentic", r.Headline);
        Assert.Equal("Authentic", Field(r, "Signature"));
        Assert.Equal("The signature has been authenticated as Authentic by Jo Lee, Signature Authenticator.", r.SignatureLine);
        Assert.Equal("Sam Jones, Head of Authentication. Signature: Jo Lee, Signature Authenticator", Field(r, "Authenticated by"));
    }

    [Fact]
    public void A_signature_without_the_add_on_is_not_checked()
    {
        var r = Build(Graded() with { Signed = true, SignatureResult = SignatureResult.Authentic });
        Assert.Equal("Not checked", Field(r, "Signature"));
        Assert.Equal("This shirt carries a signature, which was not authenticated.", r.SignatureLine);
        Assert.Equal("Grade 8 · Signature: Not checked", r.Headline);
        Assert.Equal("Sam Jones, Head of Authentication", Field(r, "Authenticated by"));
    }

    [Fact]
    public void An_unsigned_shirt_shows_no_signature_line()
    {
        var r = Build(Graded());
        Assert.Equal("No signature", Field(r, "Signature"));
        Assert.Null(r.SignatureLine);
        Assert.Equal("Grade 8", r.Headline);
    }

    [Fact]
    public void A_bought_signature_check_needs_a_result_and_a_named_authenticator()
    {
        Assert.Equal(["Signature result", "Signature authenticator's name"], SignatureCheck.Missing(Graded() with { Signed = true, SignatureAddOn = true }));
        Assert.Empty(SignatureCheck.Missing(Graded() with { Signed = true, SignatureAddOn = true, SignatureResult = SignatureResult.Inconclusive, SignatureAuthenticator = "Jo Lee" }));
        Assert.Empty(SignatureCheck.Missing(Graded() with { Signed = true }));
    }

    [Fact]
    public void A_not_authentic_signature_means_the_shirt_is_never_described_as_signed()
    {
        var a = Graded() with { Signed = true, SignatureAddOn = true, SignatureResult = SignatureResult.NotAuthentic, SignatureAuthenticator = "Jo Lee" };
        Assert.False(SignatureCheck.MayBeDescribedAsSigned(a));
        var r = Build(a);
        Assert.DoesNotContain(new[] { r.Sentence, r.Headline! }.Concat(r.KeyEvidence), t => t.Contains("signed shirt", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void A_quick_opinion_gives_no_grade_no_photos_and_a_fixed_opinion()
    {
        var a = new GradingAnswers { Service = ReportService.QuickOpinion, QuickOpinion = QuickOpinionResult.ConsistentWithPlayerSpec, Size = "M" };
        var outcome = GradeEngine.Evaluate(a, []);
        Assert.Null(outcome.Grade);
        Assert.Empty(outcome.Missing);
        Assert.False(outcome.NeedsReview);

        var r = Build(a);
        Assert.Equal(ReportService.QuickOpinion, r.Kind);
        Assert.Null(r.Grade);
        Assert.Null(r.Passed);
        Assert.Equal("Quick opinion: Consistent with player spec", r.Headline);
        Assert.Equal("Your shirt is consistent with the player-spec version for Bukayo Saka, 2023/24.", r.Sentence);
        Assert.Equal(["Service", "Opinion", "Grade"], r.Summary.Take(3).Select(f => f.Label));
        Assert.Equal("Not graded (quick opinion)", Field(r, "Grade"));
        Assert.Empty(r.Evidence);
        Assert.Equal(0, r.ImagesAnalysed);
        Assert.Equal(0, r.ImagesLicensed);
        Assert.All(r.Summary, f => Assert.False(string.IsNullOrWhiteSpace(f.Value)));
    }

    [Fact]
    public void A_quick_opinion_with_concerns_lists_them()
    {
        var a = new GradingAnswers
        {
            Service = ReportService.QuickOpinion, QuickOpinion = QuickOpinionResult.ConcernsFound,
            QuickOpinionConcerns = ["the reference shirt's sponsor is the replica heat-press version", "collar tag is a 2022 design"],
        };
        var r = Build(a);
        Assert.StartsWith("Concerns were found", r.Sentence);
        Assert.Equal(["Your shirt's sponsor is the replica heat-press version.", "Collar tag is a 2022 design."], r.KeyEvidence);
        Assert.All(r.KeyEvidence.Concat(r.KnownDifferences).Concat(r.HowItWorks).Append(r.Sentence),
            t => Assert.Empty(GradingReportBuilder.WritingProblems(t)));
    }

    [Fact]
    public void A_quick_opinion_without_an_answer_is_not_ready() =>
        Assert.Equal(["Quick opinion"], GradeEngine.Evaluate(new GradingAnswers { Service = ReportService.QuickOpinion }, []).Missing);
}
