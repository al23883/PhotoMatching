using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;
using Veriworn.Services.Grading;
using Veriworn.Services.Helpers;
using Veriworn.Services.Matching;
using Veriworn.Services.Models.Grading;

namespace Veriworn.Tests;

/// <summary>Shirts with no match photos to search: the examiner sets the grade, and the report never claims a photo match.</summary>
public class ManualGradeTests
{
    private const string Reason = "Worn by the player and kept by the kit man since 1974";

    internal static GradingAnswers Answers(Grade? grade = Grade.Proven, string? reason = Reason) => new()
    {
        Manual = true, ManualGrade = grade, ManualReason = reason,
        Size = "M", GameKnown = true, DeclaredGame = "Leeds v Derby", Competition = "First Division", Washed = true, Wear = WearEvidence.ClearMatchWear,
        Genuine = YesNoCantTell.Yes, PlayerSpec = YesNoCantTell.Yes, ProvenanceDocuments = [ProvenanceDocument.Letter],
        ProvenanceFitsEvidence = YesNoCantTell.Yes, Signed = false,
    };

    private static readonly GameScore Matched = new("Leeds v Derby (1974-04-06)", MatchVerdict.Match, 4, 3, 0, 4, [], "", GameMatchLevel.Full, true, false, 2,
        EventName: "Leeds v Derby", EventDate: new DateOnly(1974, 4, 6));

    [Theory]
    [InlineData(Grade.Iconic)]
    [InlineData(Grade.Proven)]
    [InlineData(Grade.Matched)]
    [InlineData(Grade.Issued)]
    [InlineData(Grade.Authentic)]
    public void The_examiner_can_give_any_grade_whatever_would_limit_it(Grade grade)
    {
        var o = GradeEngine.Evaluate(Answers(grade), []);
        Assert.Equal(grade, o.Grade);
        Assert.True(o.Passed);
        Assert.Empty(o.Caps);
    }

    [Fact]
    public void It_needs_a_grade_and_a_reason_and_every_question_answered()
    {
        Assert.Null(GradeEngine.Evaluate(Answers(grade: null), []).Grade);
        Assert.Null(GradeEngine.Evaluate(Answers(reason: " "), []).Grade);
        Assert.Null(GradeEngine.Evaluate(Answers() with { Wear = null }, []).Grade);
    }

    [Fact]
    public void A_shirt_that_is_not_genuine_or_does_not_fit_still_fails()
    {
        Assert.True(GradeEngine.Evaluate(Answers() with { Genuine = YesNoCantTell.No }, []).Failed);
        Assert.True(GradeEngine.Evaluate(Answers() with { Inconsistencies = ["Wrong badge"] }, []).Failed);
    }

    [Fact]
    public void The_examiner_can_fail_a_shirt_by_hand_with_a_reason()
    {
        var a = Answers(grade: null, reason: "Labels are from a later season") with { ManualFailed = true };
        var o = GradeEngine.Evaluate(a, []);
        Assert.True(o.Failed);
        Assert.Null(o.Grade);
        Assert.Contains("did not pass", GradeWording.Summary(o, a, null, null));
        Assert.Equal(ShirtProgress.DidNotPass, ShirtProgressRules.Of(new ShirtProgressFacts(true, true, null, false, a, false, false)));

        Assert.Null(GradeEngine.Evaluate(a with { ManualReason = null }, []).Passed); // no reason yet
        Assert.False(GradeEngine.Evaluate(a with { Manual = false }, []).Failed);     // graded by photo match again
    }

    [Fact]
    public void A_long_reason_starts_on_page_1_and_is_printed_in_full_after_it()
    {
        GradingReport Report(string reason)
        {
            var a = Answers(reason: reason);
            return GradingReportBuilder.Build(new GradingReportInput(new Shirt { Id = 1, Title = "Leeds 1974" }, a, GradeEngine.Evaluate(a, []),
                [], [], new Dictionary<int, ShirtFeature>(), 0, null, null, null, null));
        }
        // Printed as written, not put through the report's own wording rules.
        var brief = Report("reference 1234, 100% cotton");
        Assert.Equal("Reference 1234, 100% cotton.", brief.KeyEvidence[0]);
        Assert.Null(brief.ManualReason);

        var one = string.Join(" ", Enumerable.Repeat("The labels are right for the period.", 40));
        var full = Report($"{one}\n\nthe letter is from the kit man");
        Assert.InRange(full.KeyEvidence[0].Length, 200, 440);
        Assert.EndsWith("period. Continued on the evidence page.", full.KeyEvidence[0]);
        Assert.Equal([one, "The letter is from the kit man."], full.ManualReason!);
        Assert.EndsWith("… Continued on the evidence page.", Report(string.Join(" ", Enumerable.Repeat("word", 200))).KeyEvidence[0]);
    }

    [Fact]
    public void Photo_results_do_not_count_and_the_grade_is_ignored_once_it_is_switched_off()
    {
        var o = GradeEngine.Evaluate(Answers(Grade.Issued), [Matched]);
        Assert.Equal((Grade.Issued, PhotoMatchResult.No), (o.Grade, o.PhotoMatch));
        Assert.Null(o.MatchedGame);
        Assert.Equal(Grade.Matched, GradeEngine.Evaluate(Answers(Grade.Iconic) with { Manual = false }, [Matched]).Grade);
        Assert.Equal(Grade.Issued, GradeEngine.Evaluate(Answers(Grade.Iconic) with { Manual = false }, []).Grade);
    }

    [Theory]
    [InlineData(Grade.Iconic)]
    [InlineData(Grade.Proven)]
    [InlineData(Grade.Matched)]
    public void The_report_says_it_was_graded_by_hand_and_never_photo_matched(Grade grade)
    {
        var a = Answers(grade);
        var r = GradingReportBuilder.Build(new GradingReportInput(new Shirt { Id = 1, Title = "Leeds 1974", PlayerName = "A Player" }, a, GradeEngine.Evaluate(a, []),
            [], [], new Dictionary<int, ShirtFeature>(), 0, "TM-1", "Sam Jones", new DateTime(2026, 12, 23), null));
        string Field(string label) => r.Summary.Single(f => f.Label == label).Value;

        Assert.True(r.Manual);
        Assert.Equal((Grades.Label(grade), "Manually graded"), (r.Grade, r.GradeName));
        Assert.Equal("No, graded by hand", Field("Photo match"));
        Assert.Equal("Not matched", Field("Matched game"));
        Assert.Equal($"{Grades.Label(grade)} · Manually graded", Field("Grade"));
        Assert.Contains("hasn't been photo-matched", r.Sentence);
        Assert.Equal("Graded by hand · Not photo-matched", r.GradeSummary);
        Assert.StartsWith(Reason, r.KeyEvidence[0]);
        Assert.Empty(r.Evidence);
        Assert.Contains(r.ProvenanceNotes, n => n.Contains("Leeds v Derby") && n.Contains("not been photo-matched"));
    }

    [Fact]
    public void Added_photos_and_links_are_in_the_report_only_when_graded_by_hand()
    {
        List<ManualEvidence> added = [new(FileId: 5, Caption: "Player wearing it"), new(Url: "https://example.com/auction")];
        GradingReport Report(GradingAnswers a) => GradingReportBuilder.Build(new GradingReportInput(new Shirt { Id = 1, Title = "Leeds 1974" }, a,
            GradeEngine.Evaluate(a, []), [], [], new Dictionary<int, ShirtFeature>(), 0, null, null, null, null));

        Assert.Equal(added, Report(Answers() with { ManualEvidence = added }).ManualEvidence);
        Assert.Null(Report(Answers() with { ManualEvidence = added, Manual = false }).ManualEvidence);
    }

    [Theory]
    [InlineData("example.com/a", "https://example.com/a")]
    [InlineData(" http://example.com/a ", "http://example.com/a")]
    [InlineData("  ", null)]
    [InlineData("javascript://alert(1)", "refused")]
    [InlineData("not a link", "refused")]
    public void Only_web_addresses_are_links(string typed, string? expected) =>
        Assert.Equal(expected, WebLink.TryClean(typed, out var url) ? url : "refused");

    [Fact]
    public void The_setup_goes_from_photos_straight_to_grading_and_the_documents()
    {
        var f = new ShirtProgressFacts(true, false, null, false, Answers(), false, false);
        Assert.Equal(ShirtProgress.NeedsPhotos, ShirtProgressRules.Of(f));
        Assert.Equal(ShirtProgress.NeedsGrading, ShirtProgressRules.Of(f with { HasPhotos = true }));
        Assert.Equal(ShirtProgress.NeedsGrading, ShirtProgressRules.Of(f with { HasPhotos = true, LatestRun = RunStatus.Failed }));
        Assert.Equal(ShirtProgress.ReadyToIssue, ShirtProgressRules.Of(f with { HasPhotos = true, HasGrade = true }));
    }

    [Fact]
    public async Task It_saves_with_no_search_at_all_and_can_then_be_issued()
    {
        using var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Users.Add(new AppUser { Id = "ann", UserName = "ann" });
        db.Companies.Add(new Company { Id = 1, Name = "Iconic", Slug = "iconic", Members = [new() { UserId = "ann", Role = CompanyRole.User }] });
        db.Shirts.Add(new Shirt { Id = 10, CompanyId = 1, Title = "Leeds 1974" });
        await db.SaveChangesAsync();
        var user = new FakeCurrentUser("ann");
        var company = new CurrentCompany(db, user);
        await company.OpenAsync("iconic");
        var grading = new GradingService(db, user, company);
        async Task<List<string>> Blockers()
        {
            var saved = await db.ShirtGradings.AsNoTracking().SingleAsync();
            return ShirtReportService.Blockers(await grading.LoadAsync((await grading.MyShirtAsync(10))!, saved, GradingService.Parse(saved.AnswersJson)));
        }

        var r = (await grading.SaveAsync(10, new ApiGradingRequest(Answers()))).Value!;
        Assert.Equal(("10", "Manually graded"), (r.Result.Grade, r.Result.GradeName));
        Assert.Equal(Grade.Proven, (await db.ShirtGradings.AsNoTracking().SingleAsync()).Grade);
        Assert.Empty(await Blockers());

        // Its photos must have been added to this shirt's report, and its links must be web addresses.
        db.StoredFiles.AddRange(
            new StoredFile { Id = 5, Kind = StoredFileKind.ReportEvidence, CompanyId = 1, ShirtId = 10 },
            new StoredFile { Id = 6, Kind = StoredFileKind.ReportEvidence, CompanyId = 1, ShirtId = 11 },
            new StoredFile { Id = 7, Kind = StoredFileKind.ShirtDocument, CompanyId = 1, ShirtId = 10 });
        await db.SaveChangesAsync();
        async Task<bool> Saves(params ManualEvidence[] e) => (await grading.SaveAsync(10, new ApiGradingRequest(Answers() with { ManualEvidence = [.. e] }))).Value is not null;
        Assert.False(await Saves(new ManualEvidence(FileId: 6)));
        Assert.False(await Saves(new ManualEvidence(FileId: 7)));
        Assert.False(await Saves(new ManualEvidence(Url: "ftp://example.com")));
        Assert.True(await Saves(new ManualEvidence(FileId: 5, Caption: " Worn "), new ManualEvidence(Url: "example.com"), new ManualEvidence()));
        Assert.Equal([new ManualEvidence(5, null, "Worn"), new ManualEvidence(null, "https://example.com")],
            GradingService.Parse((await db.ShirtGradings.AsNoTracking().SingleAsync()).AnswersJson).ManualEvidence);

        // Taking the grade away again leaves none behind.
        await grading.SaveAsync(10, new ApiGradingRequest(Answers(grade: null)));
        Assert.Null((await db.ShirtGradings.AsNoTracking().SingleAsync()).Grade);
        Assert.Contains("Choose the grade", Assert.Single(await Blockers()));

        // Failed by the examiner: any grade picked before goes, and nothing can be issued.
        var failed = (await grading.SaveAsync(10, new ApiGradingRequest(Answers() with { ManualFailed = true }))).Value!;
        Assert.Equal((null, false), (failed.Result.Grade, failed.Result.Passed));
        Assert.Null(failed.Answers.ManualGrade);
        Assert.Contains("failed authentication", Assert.Single(await Blockers()));
    }
}
