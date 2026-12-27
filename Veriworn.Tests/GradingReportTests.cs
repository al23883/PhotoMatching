using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Grading;
using Veriworn.Services.Matching;

namespace Veriworn.Tests;

/// <summary>Grading spec section 5: the fixed report layout and the writing rules.</summary>
public class GradingReportTests
{
    private static readonly string[] FieldOrder =
    [
        "Grade", "Photo match", "Washed", "Autograph", "Provenance", "Alterations", "Physically inspected in person", "Hologram label",
        "Player", "Club", "Season and kit", "Manufacturer and size", "Name and number", "Competition", "Matched game", "Match date",
        "Season", "Kit", "Sleeve", "Manufacturer", "Size", "Games checked", "Report reference", "Verify online", "Authenticated by", "Date issued",
    ];

    private static int _id = 40_000;

    // Where a random pattern crosses each area, so every one counts in full (plain alignment counts for less).
    private static ShirtFeature Feature(FeatureArea area, int refImage = 1, string refBox = "400,300,50,50") =>
        new() { Id = ++_id, Area = area, Category = FeatureCategory.PatternAlignment, Permanence = Permanence.Permanent, RefImageId = refImage, RefBox = refBox };

    private static Shirt Shirt() => new()
    {
        Id = 1, Title = "Saka home", Club = "Arsenal", Season = "2023/24", KitType = "Home", PlayerName = "Bukayo Saka",
        NameOnBack = "SAKA", SquadNumber = "7", SleeveLength = "Short", Manufacturer = "adidas",
    };

    private static GradingAnswers Answers(bool washed = false, PreCheck[]? failed = null) => new()
    {
        PreChecks = Enum.GetValues<PreCheck>().ToDictionary(p => p, p => failed?.Contains(p) == true ? YesNoCantTell.No : YesNoCantTell.Yes),
        Washed = washed, Wear = WearEvidence.ClearMatchWear, PlayerSpec = YesNoCantTell.Yes, Genuine = YesNoCantTell.Yes,
        Size = "M", Competition = "Premier League", GameKnown = false, NoProvenanceDocuments = true, ProvenanceFitsEvidence = YesNoCantTell.Yes, Signed = false,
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
    public void A_feature_found_on_another_customer_photo_is_shown_on_that_photo()
    {
        var crest = Feature(FeatureArea.CrestPlacement, refImage: 1, refBox: "400,300,60,60");
        var badge = Feature(FeatureArea.NameAndNumberPrint, refImage: 1, refBox: "500,320,60,60");
        var sponsor = Feature(FeatureArea.FrontSponsorPlacement, refImage: 2, refBox: "200,400,300,120"); // on a sponsor close-up
        var photo = Photo(1, "Arsenal v Everton", 11,
            (crest, FindingResult.Consistent, "High", "Same crest."),
            (badge, FindingResult.Consistent, "High", "Same badge."),
            (sponsor, FindingResult.Consistent, "High", "Same sponsor print."));
        var r = Build(Shirt(), Answers(), [photo], [crest, badge, sponsor]);

        var e = Assert.Single(r.Evidence);
        Assert.Equal(1, e.ShirtImageId); // the photo with most of the features
        var onMain = e.Marks.Where(m => m.FeatureId != sponsor.Id).ToList();
        Assert.All(onMain, m => { Assert.Null(m.ShirtImageId); Assert.NotNull(m.RefBox); });
        var own = Assert.Single(e.Marks, m => m.FeatureId == sponsor.Id);
        Assert.Equal(2, own.ShirtImageId);
        Assert.NotNull(own.ShirtCrop);
        Assert.NotNull(own.RefBox);
        // The circle sits inside its own crop.
        Assert.InRange(own.RefBox![0], 0, 1000);
        Assert.InRange(own.RefBox[0] + own.RefBox[2], 0, 1000);
    }

    [Fact]
    public void Features_are_named_by_location_no_caption_repeats_and_the_key_evidence_count_matches_the_list()
    {
        var (c, f) = FullMatch();
        foreach (var x in f) x.Region = "Wearer's left chest, beside the crest";
        f[0].Region = "Everton crest, right chest";
        var r = Build(Shirt(), Answers(), c, f);
        foreach (var e in r.Evidence)
            Assert.Equal(e.Marks.Count, e.Marks.Select(m => m.Caption[(m.Caption.IndexOf(' ') + 1)..]).Distinct().Count());
        Assert.Contains(r.Evidence.SelectMany(e => e.Marks), m => m.Caption.Contains("Crest placement, Everton crest, right chest: matches"));
        Assert.Contains(r.Evidence.SelectMany(e => e.Marks), m => m.Caption.Contains(", left chest"));
        var line = Assert.Single(r.KeyEvidence, k => k.Contains("unique feature"));
        var count = int.Parse(line[..line.IndexOf(' ')]);
        var listed = line[(line.IndexOf(": ") + 2)..].TrimEnd('.').Split("; ");
        Assert.Equal(count, listed.Length);
        Assert.Equal("Physically inspected by Iconic", GradingReportBuilder.InspectedLabel("Iconic"));
        // Every circle knows its feature, so a person can move or resize it.
        Assert.All(r.Evidence.SelectMany(e => e.Marks), m => Assert.Contains(f, x => x.Id == m.FeatureId));
    }

    [Fact]
    public void A_photo_matched_shirt_shows_every_matching_photo_with_numbered_captions()
    {
        var (c, f) = FullMatch();
        var r = Build(Shirt(), Answers(), c, f);
        Assert.Equal("10★", r.Grade);
        Assert.Equal(EvidenceKind.Matches, r.EvidenceKind);
        Assert.Equal(4, r.Evidence.Count);
        Assert.Equal(4, r.ImagesLicensed);
        Assert.Equal(240, r.ImagesAnalysed);
        var first = r.Evidence[0];
        Assert.Equal(1, first.ComparisonId); // the photo with the most matching features comes first
        Assert.Equal(["1. Crest placement: matches", "2. Front sponsor placement: matches", "3. Mud and stains: matches"], first.Marks.Select(m => m.Caption));
        Assert.All(r.Evidence.SelectMany(e => e.Marks), m => Assert.True(m.MatchBox is { } b && b.All(v => v is >= 0 and <= 1000)));
        Assert.Equal("Iconic", r.GradeName);
        Assert.Equal("10★ Iconic", r.Summary.Single(x => x.Label == "Grade").Value);
        Assert.Equal("Yes, 1 game, 4 images", r.Summary.Single(x => x.Label == "Photo match").Value);
        Assert.Equal("Arsenal v Everton", r.Summary.Single(x => x.Label == "Matched game").Value);
        Assert.Equal("19 May 2024", r.Summary.Single(x => x.Label == "Match date").Value);
        Assert.Equal("Unwashed", r.Summary.Single(x => x.Label == "Washed").Value);
        Assert.Equal("2023/24 Home, Short sleeve", r.Summary.Single(x => x.Label == "Season and kit").Value);
        Assert.Equal("adidas, M", r.Summary.Single(x => x.Label == "Manufacturer and size").Value);
        Assert.Equal("TM-000055", r.Summary.Single(x => x.Label == "Hologram label").Value);
        Assert.Equal("Photo-matched in 4 images · Unwashed", r.GradeSummary);
    }

    [Fact]
    public void Details_are_confirmed_by_default_and_every_confirmed_detail_is_shown()
    {
        var (c, f) = FullMatch();
        var design = Feature(FeatureArea.KitDesign); // not unique: left off the report unless confirmed
        f.Add(design);
        c[0].Findings.Add(new FeatureFinding { ShirtFeatureId = design.Id, Result = FindingResult.Consistent, Certainty = "High", ExaminerAnswer = FeatureAnswer.Match });
        c[0].Findings.Single(x => x.ShirtFeatureId == f[0].Id).ExaminerAnswer = FeatureAnswer.Match; // the crest, confirmed
        var r = Build(Shirt(), Answers(), c, f);
        var photo = r.Evidence.Single(e => e.ComparisonId == 1);
        Assert.Contains(photo.Marks, m => m.Area == FeatureArea.KitDesign && m.Confirmed);
        Assert.Contains(photo.Marks, m => m.Area == FeatureArea.CrestPlacement && m.Confirmed);
        Assert.Contains(photo.Marks, m => m.Area == FeatureArea.FrontSponsorPlacement && m.Confirmed); // by default
        // A detail the examiner unticked is left off.
        c[2].Findings.Single(x => x.ShirtFeatureId == f[3].Id).Rejected = true;
        Assert.DoesNotContain(Build(Shirt(), Answers(), c, f).Evidence.Single(e => e.ComparisonId == 3).Marks, m => m.Area == FeatureArea.SleeveSponsorAndPatchPlacement);
    }

    [Fact]
    public void A_photo_is_only_shown_once_it_is_confirmed()
    {
        var (c, f) = FullMatch();
        var crest = f[0];
        var unclear = Photo(9, "Arsenal v Everton", null, (crest, FindingResult.Consistent, "Low", ""));
        c.Add(unclear);
        Assert.DoesNotContain(Build(Shirt(), Answers(), c, f).Evidence, e => e.ComparisonId == 9);

        // A detail marked Match isn't enough: only a confirmed photo is shown.
        unclear.Findings[0].ExaminerAnswer = FeatureAnswer.Match;
        Assert.DoesNotContain(Build(Shirt(), Answers(), c, f).Evidence, e => e.ComparisonId == 9);
        unclear.Review = ReviewStatus.Confirmed;
        Assert.Contains(Build(Shirt(), Answers(), c, f).Evidence, e => e.ComparisonId == 9);
    }

    [Fact]
    public void A_shirt_matched_to_two_games_lists_both_and_shows_their_photos()
    {
        var (c, f) = FullMatch();
        var ok = FindingResult.Consistent;
        c.Add(Photo(20, "Chelsea v Arsenal", null, (f[0], ok, "High", ""), (f[1], ok, "High", "")));
        c[^1].Review = ReviewStatus.Confirmed;
        var r = Build(Shirt(), Answers(), c, f);
        Assert.Equal("Arsenal v Everton (also Chelsea v Arsenal)", r.Summary.Single(x => x.Label == "Matched game").Value);
        Assert.Contains(r.KeyEvidence, k => k.StartsWith("Also found in 1 match photo from Chelsea v Arsenal"));
        Assert.Contains(r.Evidence, e => e.ComparisonId == 20);
    }

    [Fact]
    public void Near_identical_burst_shots_are_all_shown()
    {
        var (c, f) = FullMatch();
        c[0].Sighting!.SourceImage!.PictureHash = 0b1111;
        c[3].Sighting!.SourceImage!.PictureHash = 0b1110;
        var r = Build(Shirt(), Answers(), c, f);
        Assert.Contains(r.Evidence, e => e.ComparisonId == 1);
        Assert.Contains(r.Evidence, e => e.ComparisonId == 4);
    }

    [Fact]
    public void A_shirt_that_failed_has_no_grade_shows_why_and_no_photo_without_a_confirmed_match()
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
        Assert.Null(r.Grade);
        Assert.False(r.Passed);
        Assert.Equal("Failed: no grade", r.Summary.Single(x => x.Label == "Grade").Value);
        Assert.Equal(EvidenceKind.Contradictions, r.EvidenceKind);
        // The one clear contradiction; the other photo has no detail marked Match, so it is never shown.
        Assert.Equal([1], r.Evidence.Select(e => e.ComparisonId));
        var photo = r.Evidence[0];
        Assert.Equal("1. Name and number print: does not match – your shirt's 7 sits 2 cm lower", photo.Marks.Single(m => !m.Matches).Caption);
        Assert.All(r.Evidence, e => Assert.False(string.IsNullOrEmpty(e.Result)));
        Assert.Contains(r.KeyEvidence, k => k.Contains("do not match your shirt: name and number print"));
    }

    [Fact]
    public void A_shirt_failed_on_pre_checks_shows_no_photos_and_lists_the_checks()
    {
        var r = Build(Shirt(), Answers(failed: [PreCheck.CompetitionPatches]), [], []);
        Assert.Null(r.Grade);
        Assert.False(r.Passed);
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
        Assert.Equal("Issued", r.GradeName);
        Assert.Equal("Private collection, documented", r.Summary.Single(x => x.Label == "Provenance").Value);
        Assert.Equal("Not matched", r.Summary.Single(x => x.Label == "Matched game").Value);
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
    public void A_signature_only_check_is_graded_AUTHENTIC_under_signature_grade()
    {
        var a = new GradingAnswers { Service = ReportService.SignatureOnly, Size = "L", Signed = true, HologramLocation = "next to the signature",
            SignatureResult = SignatureResult.Authentic, SignatureAuthenticator = "Sam Jones" };
        var r = Build(Shirt(), a, [], []);
        Assert.Equal("AUTHENTIC", r.Grade);
        Assert.Equal("Signature", r.GradeName);
        Assert.True(r.SignatureGrade);
        Assert.True(r.Passed);
        Assert.Equal("Authentic · Signature", r.Summary.Single(x => x.Label == "Grade").Value);
        Assert.Equal("Not checked", r.Summary.Single(x => x.Label == "Photo match").Value);
        Assert.Equal("TM-000055, next to the signature", r.Summary.Single(x => x.Label == "Hologram label").Value);
        Assert.Equal("Signature checked · Shirt not graded", r.GradeSummary);
    }

    [Fact]
    public void A_passing_signature_add_on_is_a_badge_beside_the_shirt_grade()
    {
        var a = Answers() with { Signed = true, SignatureAddOn = true, SignatureResult = SignatureResult.Authentic, SignatureAuthenticator = "Sam Jones" };
        var r = Build(Shirt(), a, [], []);
        Assert.Equal("8 Issued · Signature: Authentic", r.Headline);
        Assert.Equal("Signed, Authentic", r.Summary.Single(x => x.Label == "Autograph").Value);
        // A signature that fails gets no badge.
        Assert.Equal("8 Issued", Build(Shirt(), a with { SignatureResult = SignatureResult.NotAuthentic }, [], []).Headline);
    }

    [Fact]
    public void The_inspection_rows_are_carried_onto_the_report()
    {
        var a = Answers() with { Inspection = [new InspectionCheck("Wash and size labels", "Correct", "Codes match the player shirt.")] };
        var row = Assert.Single(Build(Shirt(), a, [], []).Inspection!);
        Assert.Equal("Wash and size labels", row.Check);
    }

    [Fact]
    public void Circles_are_moved_into_the_crop()
    {
        var crop = GradingReportBuilder.Crop([[400, 300, 100, 100]], null);
        Assert.Equal([340, 240, 220, 220], crop);
        Assert.Equal([273, 273, 455, 455], GradingReportBuilder.Within([400, 300, 100, 100], crop));
        Assert.Equal([0, 0, 1000, 1000], GradingReportBuilder.Crop([], null));
    }

    [Fact]
    public void Feature_details_keep_their_whole_first_sentence()
    {
        const string seen = "a lighter chevron apex on the lower body sits near the vertical centre, well below the CAZOO letters and slightly to the left. More text.";
        Assert.Equal("A lighter chevron apex on the lower body sits near the vertical centre, well below the CAZOO letters and slightly to the left",
            GradingReportBuilder.Detail(seen));

        // A long sentence is kept whole: no cut and no ellipsis.
        var words = string.Join(' ', Enumerable.Repeat("word", 80));
        Assert.Equal("W" + words[1..], GradingReportBuilder.Detail(words));
    }

    // ---- the wording of every other answer ------------------------------------------------------

    private static string Row(GradingReport r, string label) => r.Summary.Single(x => x.Label == label).Value;

    [Theory]
    [InlineData("Away", "Away")]
    [InlineData("third kit", "Third")]
    [InlineData("GK", "Goalkeeper")]
    [InlineData("Centenary", "Special")]
    [InlineData(null, "Not confirmed")]
    public void The_kit_is_one_of_a_few_words(string? kit, string printed)
    {
        var shirt = Shirt();
        shirt.KitType = kit;
        Assert.Equal(printed, Row(Build(shirt, Answers(), [], []), "Kit"));
    }

    [Theory]
    [InlineData(ProvenanceDocument.ClubOrKitStaffRecord, true, "Club source, with game documents")]
    [InlineData(ProvenanceDocument.ClubOrKitStaffRecord, false, "Club source, documented")]
    [InlineData(ProvenanceDocument.AuctionRecordWithHistory, false, "Auction record, documented")]
    [InlineData(ProvenanceDocument.SignedStatement, true, "Private collection, with game documents")]
    [InlineData(ProvenanceDocument.Letter, false, "Private collection, documented")]
    public void Provenance_says_where_it_came_from(ProvenanceDocument document, bool game, string printed)
    {
        var r = Build(Shirt(), Answers() with { NoProvenanceDocuments = false, ProvenanceDocuments = [document], ProvenanceLinksGame = game, ProvenanceGame = "Arsenal v Everton" }, [], []);
        Assert.Equal(printed, Row(r, "Provenance"));
        Assert.Equal(game, r.ProvenanceNotes.Contains("The documents link your shirt to Arsenal v Everton."));
    }

    [Fact]
    public void Every_document_and_quick_opinion_has_a_name()
    {
        Assert.Equal(Enum.GetValues<ProvenanceDocument>().Length, Enum.GetValues<ProvenanceDocument>().Select(GradingReportBuilder.DocumentLabel).Distinct().Count());
        Assert.Equal("Not confirmed", GradingReportBuilder.QuickOpinionLabel(null));
        Assert.Equal("No opinion has been given yet.", GradingReportBuilder.QuickOpinionSentence(new(), Shirt()));
    }

    [Theory]
    [InlineData(SignatureResult.AuthenticPhotoMatched, "Signature photo-matched to the player signing this shirt, checked by Jo.")]
    [InlineData(SignatureResult.NotAuthentic, "The signature was checked by Jo and did not pass.")]
    public void A_signature_only_report_says_what_was_found(SignatureResult result, string evidence) =>
        Assert.Contains(evidence, Build(Shirt(), new GradingAnswers { Service = ReportService.SignatureOnly, Size = "M", Signed = true, SignatureResult = result, SignatureAuthenticator = "Jo" }, [], []).KeyEvidence);

    [Fact]
    public void Shots_from_one_burst_are_shown_once_and_repeated_captions_are_told_apart()
    {
        ShirtFeature[] f = [Feature(FeatureArea.RipsPullsAndHoles), Feature(FeatureArea.RipsPullsAndHoles), Feature(FeatureArea.CrestPlacement), Feature(FeatureArea.FabricPattern)];
        foreach (var x in f) x.Region = "left sleeve";
        (ShirtFeature, FindingResult, string, string)[] all = [.. f.Select(x => (x, FindingResult.Consistent, "High", "same"))];
        var photos = new[] { Photo(1, "Arsenal v Everton", 0, all), Photo(2, "Arsenal v Everton", 1, all), Photo(3, "Arsenal v Everton", -1, all) };
        var r = Build(Shirt(), Answers(), [.. photos], [.. f]);
        // On a shirt that failed, photos taken a moment apart show the same contradiction once.
        (ShirtFeature, FindingResult, string, string)[] differ = [.. f.Select(x => (x, FindingResult.Inconsistent, "Medium", "differs"))];
        var bad = Build(Shirt(), Answers() with { Genuine = YesNoCantTell.No }, [Photo(1, "Arsenal v Everton", 0, differ), Photo(2, "Arsenal v Everton", 1, differ), Photo(3, "Arsenal v Everton", -1, differ), Photo(4, "Arsenal v Everton", null, differ)], [.. f]);
        Assert.Equal([101, 103, 104], bad.Evidence.Select(e => e.SourceImageId));
        Assert.Equal([101], Build(Shirt(), Answers() with { Genuine = YesNoCantTell.No }, [Photo(1, "Arsenal v Everton", 0, differ), Photo(2, "Arsenal v Everton", 1, differ)], [.. f]).Evidence.Select(e => e.SourceImageId));
        Assert.Contains(r.Evidence[0].Marks, m => m.Caption.Contains("(2)"));
        Assert.Equal(4, r.Evidence[0].Marks.Select(m => m.Caption).Distinct().Count());
        // The ones left out of the evidence are still listed once the examiner confirms them, whatever they were read as.
        var verdicts = new[] { MatchVerdict.Match, MatchVerdict.ProbableMatch, MatchVerdict.Inconclusive, MatchVerdict.NotMatch };
        var confirmed = verdicts.Select((v, n) => { var p = Photo(10 + n, $"Game {n}", null, all[0]); p.Verdict = v; p.Review = ReviewStatus.Confirmed; return p; }).ToList();
        Assert.Superset(new HashSet<string?> { "Match", "Probable match", "Inconclusive", "Not a match" }, Build(Shirt(), Answers(), confirmed, [.. f]).Evidence.Select(e => e.Result).ToHashSet());
    }
}
