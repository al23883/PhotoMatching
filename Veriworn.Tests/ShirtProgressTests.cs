using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;
using Veriworn.Services.Grading;
using Veriworn.Services.Helpers;
using Veriworn.Services.Models.Shirts;

namespace Veriworn.Tests;

/// <summary>The shirts list says how far each shirt has got, and opens it at the step to carry on from.</summary>
public class ShirtProgressTests
{
    private static readonly GradingAnswers Answered = new()
    {
        Size = "L", GameKnown = false, Competition = "Premier League", Washed = false, Wear = Enum.GetValues<WearEvidence>()[0],
        Genuine = YesNoCantTell.Yes, PlayerSpec = YesNoCantTell.Yes, NoProvenanceDocuments = true,
        ProvenanceFitsEvidence = YesNoCantTell.Yes, Signed = false,
    };

    // Everything done but the issuing; each test takes something away.
    private static readonly ShirtProgressFacts Graded = new(true, true, RunStatus.Completed, true, Answered, true, false);

    private static void Expect(ShirtProgress progress, SetupStep step, ShirtProgressFacts facts)
    {
        Assert.Equal(progress, ShirtProgressRules.Of(facts));
        Assert.Equal(step, ShirtProgressRules.NextStep(progress));
    }

    [Fact]
    public void Each_step_not_done_yet_is_the_one_to_carry_on_from()
    {
        Expect(ShirtProgress.NeedsDetails, SetupStep.Details, Graded with { DetailsComplete = false });
        Expect(ShirtProgress.NeedsAnswers, SetupStep.Details, Graded with { Answers = Answered with { Size = null } });
        Expect(ShirtProgress.NeedsPhotos, SetupStep.Photos, Graded with { HasPhotos = false, LatestRun = null });
        Expect(ShirtProgress.ReadyToSearch, SetupStep.Images, Graded with { LatestRun = null });
        Expect(ShirtProgress.SearchFailed, SetupStep.Result, Graded with { LatestRun = RunStatus.Failed });
        Expect(ShirtProgress.NeedsGrading, SetupStep.Grading, Graded with { HasGrade = false });
        Expect(ShirtProgress.ReadyToIssue, SetupStep.Documents, Graded);
        Expect(ShirtProgress.Issued, SetupStep.Documents, Graded with { Issued = true });
    }

    [Fact]
    public void The_details_are_not_complete_without_the_customers()
    {
        var shirt = new Shirt { Club = "Arsenal", Season = "2024/25", KitType = "Home", Manufacturer = "Adidas", SleeveLength = "Short",
            PlayerName = "Smith", SquadNumber = "9", NameOnBack = "SMITH", Notes = "The crest" };
        Assert.False(ShirtProgressRules.DetailsComplete(shirt));
        shirt.Apply(new ApiShirtCustomer("Jo", "Smith", "jo@example.com", "07700 900123", "1 High Street"));
        Assert.True(ShirtProgressRules.DetailsComplete(shirt));
    }

    [Fact]
    public void A_grade_from_the_answers_alone_still_waits_for_a_game_to_be_settled() =>
        Expect(ShirtProgress.NeedsGrading, SetupStep.Grading, Graded with { GameSettled = false });

    [Fact]
    public void A_shirt_that_is_not_genuine_did_not_pass() =>
        Expect(ShirtProgress.DidNotPass, SetupStep.Grading, Graded with { Answers = Answered with { Genuine = YesNoCantTell.No }, HasGrade = false });

    [Theory]
    [InlineData(RunStatus.Queued)]
    [InlineData(RunStatus.Scanning)]
    [InlineData(RunStatus.Reporting)]
    public void A_search_under_way_shows_even_on_an_issued_shirt(RunStatus status) =>
        Expect(ShirtProgress.Searching, SetupStep.Result, Graded with { LatestRun = status, Issued = true });

    [Fact]
    public void A_quick_opinion_needs_no_grade() =>
        Expect(ShirtProgress.ReadyToIssue, SetupStep.Documents, Graded with
        {
            HasGrade = false,
            Answers = new GradingAnswers { Service = ReportService.QuickOpinion, Size = "L", Signed = false, QuickOpinion = Enum.GetValues<QuickOpinionResult>()[0] },
        });

    [Fact]
    public async Task The_list_uses_each_shirts_newest_search_and_only_this_companys_shirts()
    {
        using var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Users.Add(new AppUser { Id = "ann", UserName = "ann" });
        db.Companies.AddRange(
            new Company { Id = 1, Name = "Iconic", Slug = "iconic", Members = [new() { UserId = "ann", Role = CompanyRole.User }] },
            new Company { Id = 2, Name = "Other", Slug = "other" });
        static Shirt Full(int id, int company) => new()
        {
            Id = id, CompanyId = company, Title = $"Shirt {id}", Club = "Arsenal", Season = "2024/25", KitType = "Home", Manufacturer = "Adidas",
            SleeveLength = "Short", PlayerName = "Smith", SquadNumber = "9", NameOnBack = "SMITH", Notes = "The crest",
            CustomerFirstName = "Jo", CustomerSurname = "Smith", CustomerEmail = "jo@example.com", CustomerPhone = "07700 900123", CustomerAddress = "1 High Street",
        };
        db.Shirts.AddRange(new Shirt { Id = 10, CompanyId = 1, Title = "Bare" }, Full(11, 1), Full(12, 1), Full(20, 2));
        foreach (var id in new[] { 11, 12 })
        {
            db.ShirtImages.Add(new ShirtImage { ShirtId = id });
            db.ShirtGradings.Add(new ShirtGrading { ShirtId = id, AnswersJson = JsonSerializer.Serialize(Answered), Grade = Enum.GetValues<Grade>()[0] });
        }
        db.Runs.AddRange(
            new InvestigationRun { Id = 1, CompanyId = 1, ShirtId = 11, Status = RunStatus.Completed },
            new InvestigationRun { Id = 2, CompanyId = 1, ShirtId = 11, Status = RunStatus.Failed },
            new InvestigationRun { Id = 3, CompanyId = 1, ShirtId = 12, Status = RunStatus.Completed });
        db.Sightings.Add(new Sighting { Id = 5, RunId = 3, SourceImageId = 1 });
        db.Comparisons.Add(new Comparison { SightingId = 5, Review = ReviewStatus.Confirmed });
        await db.SaveChangesAsync();
        var user = new FakeCurrentUser("ann");
        var company = new CurrentCompany(db, user);
        await company.OpenAsync("iconic");

        var list = (await new ShirtService(db, null!, null!, user, company).ListAsync()).ToDictionary(s => s.Id);

        Assert.Equal([10, 11, 12], list.Keys.Order());
        Assert.Equal((ShirtProgress.NeedsDetails, SetupStep.Details), (list[10].Progress, list[10].NextStep));
        Assert.Equal((ShirtProgress.SearchFailed, SetupStep.Result), (list[11].Progress, list[11].NextStep));
        Assert.Equal((ShirtProgress.ReadyToIssue, SetupStep.Documents), (list[12].Progress, list[12].NextStep));
    }
}
