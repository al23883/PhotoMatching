using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SkiaSharp;
using Veriworn.API.Filters;
using Veriworn.API.Helpers;
using Veriworn.API.Workers;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Mws;
using Veriworn.Services.Auditing;
using Veriworn.Services.Grading;
using Veriworn.Services.Helpers;
using Veriworn.Services.Imaging;
using Veriworn.Services.Investigations;
using Veriworn.Services.Matching;
using Veriworn.Services.Models.Common;
using Veriworn.Services.Storage;
using Veriworn.Services.Vision;
using Veriworn.Tests.Support;

namespace Veriworn.Tests;

/// <summary>The small pieces: names for things, reading what others wrote, and what to do when it can't be read.</summary>
public sealed class SmallHelperTests
{
    private static void AllDifferent<T>(Func<T, string> name, int expected) where T : struct, Enum => Assert.Equal(expected, Enum.GetValues<T>().Select(name).Distinct().Count());

    [Fact]
    public void Every_view_area_check_and_signature_has_its_own_words()
    {
        AllDifferent<ShirtView>(ShirtViews.Describe, Enum.GetValues<ShirtView>().Length);
        AllDifferent<FeatureArea>(FeatureAreas.Label, Enum.GetValues<FeatureArea>().Length);
        AllDifferent<PreCheck>(GradeEngine.PreCheckText, Enum.GetValues<PreCheck>().Length);
        AllDifferent<SignatureResult>(GradeWording.SignatureLabel, 5);   // both kinds of authentic read the same
        AllDifferent<MatchVerdict>(InvestigationRunner.ConfidenceFor, 4);
        Assert.Equal(FeatureArea.SleeveSponsorAndPatchPlacement, FeatureAreas.FromCategory(FeatureCategory.SleevePatch));
        Assert.Equal(["front", "back", "left side", "right side", "sides", "whole shirt"],
            new[] { CompareSides.SeenFront, CompareSides.SeenBack, CompareSide.Left, CompareSide.Right, CompareSide.Left | CompareSide.Right, CompareSide.All }.Select(CompareSides.Label));
        Assert.Equal(["short-sleeved", "short-sleeved, worn over a long-sleeved base layer", "long-sleeved", "sleeve length not known"], new[] { Sleeves.Short, Sleeves.ShortWithBaseLayer, Sleeves.Long, null }.Select(Sleeves.Describe));
        Assert.Equal("Unknown event on 1975-05-28", InvestigationRunner.EventLabel(new SourceImage { EventDate = new(1975, 5, 28) }));
        Assert.Equal("Unknown event", InvestigationRunner.EventLabel(new SourceImage()));
    }

    [Theory]
    [InlineData("10★", Grade.Iconic)]
    [InlineData(" 10 ", Grade.Proven)]
    [InlineData("9", Grade.Matched)]
    [InlineData("8", Grade.Issued)]
    [InlineData("Authentic", Grade.Authentic)]
    [InlineData("7", null)]
    [InlineData(null, null)]
    public void A_grade_is_read_from_its_label(string? label, Grade? grade) => Assert.Equal(grade, Grades.FromLabel(label));

    [Fact]
    public void What_a_shirt_without_a_photo_match_is_told()
    {
        var outcome = new GradeOutcome(Grade.Authentic, PhotoMatchResult.No, null, [], [], [], [], []);
        Assert.StartsWith("Your shirt is a genuine shirt", GradeWording.Summary(outcome, new(), null, null));
        Assert.StartsWith("Genuine shirt", GradeWording.GradeSummary(outcome, new()));
        var signature = new GradingAnswers { Service = ReportService.SignatureOnly };
        Assert.StartsWith("The signature did not pass", GradeWording.Summary(outcome with { SignaturePassed = false }, signature, null, null));
        Assert.Equal("Not graded yet.", GradeWording.Summary(outcome, signature, null, null));
        var failed = GradeEngine.Evaluate(ManualGradeTests.Answers() with { Manual = false, PreChecks = Enum.GetValues<PreCheck>().ToDictionary(p => p, _ => YesNoCantTell.No) }, []);
        Assert.Superset(new HashSet<string> { "game", "player", "season" }, failed.DoesNotFit.ToHashSet());
    }

    [Fact]
    public void Why_a_photo_was_not_compared()
    {
        string? Why(params Sighting[] seen) => InvestigationRunner.NotComparedReason(new ImageScan { Succeeded = true }, seen, false, null, false);
        Assert.StartsWith("The shirt is too small", Why(new Sighting { Visibility = 1, IdentityMatchesTarget = "Unclear" }));
        Assert.StartsWith("Players found, but none in your", Why(new Sighting { Visibility = 4, IdentityMatchesTarget = "Unclear" }));
    }

    [Fact]
    public void Saved_answers_that_cannot_be_read_count_as_none()
    {
        Assert.Null(LandmarkSet.Parse("{oops"));
        Assert.False(Poppies.NotedOnlyInPhoto("{oops"));
        Assert.Equal(new GradingAnswers().Service, Veriworn.Services.GradingService.Parse("{oops").Service);
        Assert.Equal(new ReportPoint("a", "b"), JsonSerializer.Deserialize<ReportPoint>("""{"Point":"a","Detail":"b"}"""));
        Assert.Equal("App_Data", new StorageOptions().Root);
    }

    [Theory]
    [InlineData("a.jpeg", "image/jpeg")]
    [InlineData("a.PNG", "image/png")]
    [InlineData("a.webp", "image/webp")]
    [InlineData("a.gif", "image/gif")]
    [InlineData("a.pdf", "application/pdf")]
    [InlineData("a.doc", "application/msword")]
    [InlineData("a.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [InlineData("a.txt", "text/plain")]
    [InlineData("a.html", "application/octet-stream")]
    public void Files_are_only_ever_sent_as_what_they_may_be(string name, string type)
    {
        Assert.Equal(type, ContentTypes.For(name));
        if (type.StartsWith("image/")) Assert.Equal(type, ImageLoader.MediaTypeFor(name));
    }

    [Fact]
    public void A_company_file_must_say_whose_it_is()
    {
        using var data = new TestDatabase();
        using var db = data.Open();
        Assert.Throws<ArgumentException>(() => new FileStore(db).Add([1], "a", "b", StoredFileKind.ShirtPhoto, null));
    }

    [Fact]
    public async Task Names_are_matched_from_the_database()
    {
        using var data = new TestDatabase();
        using var db = data.Open();
        var england = new Country { Name = "England", IsoCode = "GB-ENG", SortOrder = 1, NeedsReview = true, Aliases = [new CountryAlias { Name = "Angleterre" }] };
        db.Countries.Add(england);
        db.Teams.Add(new Team { Name = "Tottenham Hotspur", Country = england, Aliases = [new TeamAlias { Name = "Spurs" }] });
        db.Competitions.Add(new Competition { Name = "FA Cup", Country = england, SortOrder = 2, NeedsReview = true, Aliases = [new CompetitionAlias { Name = "The Cup" }] });
        db.Manufacturers.Add(new Manufacturer { Name = "Umbro", NeedsReview = true, Aliases = [new ManufacturerAlias { Name = "Umbro Ltd" }] });
        db.KitTypes.Add(new KitType { Name = "Away", NeedsReview = true, Aliases = [new KitTypeAlias { Name = "Change" }] });
        await db.SaveChangesAsync();
        var m = await ReferenceMatcher.LoadAsync(db);
        Assert.Equal(("England", "Tottenham Hotspur", "FA Cup", "Umbro", "Away"), (m.Country("angleterre")!.Name, m.Team("spurs")!.Name, m.Competition("the cup")!.Name, m.Manufacturer("umbro ltd")!.Name, m.KitType("change")!.Name));
        foreach (var set in new IQueryable<object>[] { db.CountryAliases, db.TeamAliases, db.CompetitionAliases, db.ManufacturerAliases, db.KitTypeAliases }) Assert.Equal(1, set.Count());
    }

    /// <summary>The tables are only given their values through the database elsewhere, so each property is read back here.</summary>
    [Fact]
    public void A_row_holds_what_is_put_in_it()
    {
        foreach (var type in typeof(Shirt).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false } && t.Namespace == typeof(Shirt).Namespace && t.GetConstructor([]) is not null))
        {
            var row = Activator.CreateInstance(type)!;
            foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p is { CanRead: true, CanWrite: true }))
            {
                var kind = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
                var value = kind == typeof(string) ? "x" : kind.IsEnum ? Enum.GetValues(kind).GetValue(0) : kind.GetConstructor([]) is not null || kind.IsValueType ? Activator.CreateInstance(kind) : p.GetValue(row);
                p.SetValue(row, value);
                Assert.Equal(value, p.GetValue(row));
            }
        }
    }

    // ---- photos ----------------------------------------------------------------------------------

    /// <summary>A JPEG with the EXIF tag phones use to say which way up it is.</summary>
    private static byte[] Turned(int orientation)
    {
        var jpeg = TestPhoto.Jpeg(64, 32);
        byte[] exif = [0xFF, 0xE1, 0, 34, .. "Exif\0\0"u8, .. "MM"u8, 0, 42, 0, 0, 0, 8, 0, 1, 1, 0x12, 0, 3, 0, 0, 0, 1, 0, (byte)orientation, 0, 0, 0, 0, 0, 0];
        return [.. jpeg[..2], .. exif, .. jpeg[2..]];
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(6, true)]
    [InlineData(7, true)]
    [InlineData(8, true)]
    public void A_photo_is_the_right_way_up_however_it_was_held(int orientation, bool sideways)
    {
        var photo = Turned(orientation);
        Assert.Equal(orientation, (int)ImageLoader.OriginOf(photo));
        using var upright = ImageLoader.DecodeUpright(photo, out var rotated);
        Assert.Equal((orientation != 1, sideways ? (32, 64) : (64, 32)), (rotated, (upright.Width, upright.Height)));
        Assert.NotEqual(0, upright.GetPixel(upright.Width / 2, upright.Height / 2).Alpha);
        Assert.Equal((upright.Width, upright.Height), ImageLoader.SizeOf(photo));
        Assert.NotNull(ImageLoader.PictureHash(photo));
    }

    [Fact]
    public void The_type_of_a_photo_comes_from_what_is_in_it()
    {
        using var bitmap = new SKBitmap(4, 4);
        using var image = SKImage.FromBitmap(bitmap);
        Assert.Equal("image/webp", ImageLoader.MediaTypeOf(image.Encode(SKEncodedImageFormat.Webp, 90).ToArray()));
        Assert.Equal("image/png", ImageLoader.MediaTypeOf(TestPhoto.Png()));
        Assert.Equal("image/gif", ImageLoader.MediaTypeOf(Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7")));
        Assert.Equal("image/jpeg", ImageLoader.MediaTypeOf([1, 2]));
        Assert.Null(ImageLoader.PictureHash([1, 2]));
        Assert.Null(ImageLoader.SizeOf([1, 2]));
        Assert.Null(ImageLoader.SizeOf(null));
    }

    [Fact]
    public void A_heavy_photo_is_saved_lighter_until_it_fits()
    {
        var loader = new ImageLoader(Options.Create(new ClaudeOptions { MaxImageBytes = 10 }), new InMemoryFiles { [1] = TestPhoto.Jpeg(300, 300) });
        Assert.Equal(("image/jpeg", 300), (loader.Load(1).MediaType, loader.Load(1).Width));
    }

    [Fact]
    public void A_washed_out_photo_is_flagged()
    {
        using var white = new SKBitmap(2000, 2000);
        white.Erase(SKColors.White);
        Assert.Contains(PhotoQuality.Check(white).Problems, p => p.StartsWith("Very bright"));
    }

    // ---- keys, the audit log and the worker ----------------------------------------------------------

    [Fact]
    public async Task A_key_saved_under_the_old_name_is_read_once_and_saved_again()
    {
        using var data = new TestDatabase();
        using var db = data.Open();
        var ring = Directory.CreateTempSubdirectory("veriworn-keys-");
        var here = Path.Combine(ring.FullName, "Veriworn.API");
        const string purpose = "Wornprint.Company.ClaudeApiKey.v1";
        var before = DataProtectionProvider.Create(ring, b => b.SetApplicationName(Path.Combine(ring.FullName, "src", "Wornprint.Api"))).CreateProtector(purpose);
        var company = new Company { Name = "Old", Slug = "old", ClaudeApiKeyProtected = before.Protect("sk-old") };
        db.Add(company);
        await db.SaveChangesAsync();
        ClaudeKeys Keys(DirectoryInfo old, IDataProtectionProvider now) => new(db, now, new FakeVision(), new HostingEnvironment { ContentRootPath = here }) { OldKeys = old };
        var current = new EphemeralDataProtectionProvider();
        Assert.Null(await Keys(new DirectoryInfo(Path.Combine(ring.FullName, "none")), current).ForCompanyAsync(company.Id));
        Assert.Contains("can't be read", (await Assert.ThrowsAsync<InvalidOperationException>(() => Keys(new(Path.Combine(ring.FullName, "none")), current).VisionForCompanyAsync(company.Id))).Message);
        Assert.Equal("sk-old", await Keys(ring, current).ForCompanyAsync(company.Id));
        Assert.Equal("sk-old", current.CreateProtector(purpose).Unprotect((await db.Companies.AsNoTracking().SingleAsync()).ClaudeApiKeyProtected!));
        Assert.True(await Keys(ring, current).HasKeyAsync(company.Id));
        ring.Delete(true);
    }

    [Fact]
    public async Task The_ai_log_is_saved_with_long_values_cut_and_an_audit_log_that_fails_is_let_go()
    {
        using var data = new TestDatabase();
        var services = new ServiceCollection().AddDbContext<VeriwornDbContext>(data.Configure).BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        await new DbAiCallLog(services).WriteAsync(new AiCallEntry { CallId = Guid.NewGuid(), Turn = 2, Stage = new string('s', 50), Model = "m", Kind = "batch", ItemId = "7", Trace = new(), RequestJson = "{}", Error = new string('e', 3000) }, default);
        using (var db = data.Open())
        {
            var row = await db.AiLogs.SingleAsync();
            Assert.Equal((2, 30, 2000, "7"), (row.Turn, row.Stage.Length, row.Error!.Length, row.ItemId));
        }
        var broken = new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        await new DbAuditLog(broken, NullLogger<DbAuditLog>.Instance).WriteAsync(new AuditEntry(AuditArea.Shirts, "x"));
        var audit = new AuditAttribute(AuditArea.Shirts, "Shirt added");
        Assert.Equal((AuditArea.Shirts, "Shirt added"), (audit.Area, audit.Action));
    }

    [Fact]
    public async Task The_worker_ends_when_there_is_nothing_more_to_come()
    {
        using var data = new TestDatabase();
        var services = new ServiceCollection().AddDbContext<VeriwornDbContext>(data.Configure).BuildServiceProvider();
        var queue = Channel.CreateUnbounded<int>();
        queue.Writer.Complete();
        using var worker = new InvestigationWorker(queue, services.GetRequiredService<IServiceScopeFactory>(), NullLogger<InvestigationWorker>.Instance);
        await worker.StartAsync(default);
        await worker.ExecuteTask!;
    }

    [Fact]
    public void An_error_of_an_unknown_kind_is_a_server_error() =>
        Assert.Equal(500, Assert.IsType<StatusCodeResult>(new Veriworn.API.Controllers.StatusController(null!).ToActionResult(new ServiceError((ServiceErrorKind)99, null))).StatusCode);

    [Fact]
    public void Someone_in_no_company_is_told_so() => Assert.Contains("don't belong to a company", ServiceError.NoCompany().Message);

    // ---- what other sites write ------------------------------------------------------------------------

    [Theory]
    [InlineData("""[["Reactive",1],{"a":2},"x"]""", """{"a":"x"}""")]
    [InlineData("""[["Date","2024-01-01"]]""", "\"2024-01-01\"")]
    [InlineData("""[["Set",1,1],5]""", "[5,5]")]
    [InlineData("""[["Date"]]""", null)]
    [InlineData("""[["Ref"]]""", null)]
    [InlineData("""[{"me":0,"far":99}]""", """{"me":null,"far":null}""")]
    [InlineData("[]", null)]
    public void Page_data_is_unpacked(string flat, string? expected) => Assert.Equal(expected, NuxtPayload.FromHtml($"""<script id="__NUXT_DATA__">{flat}</script>""")?.ToJsonString());

    [Fact]
    public void The_search_through_page_data_ends()
    {
        JsonNode node = new JsonObject();
        for (var i = 0; i < 50; i++) node = new JsonArray(node);
        Assert.Null(NuxtPayload.Find(node, _ => true));
        Assert.Null(NuxtPayload.Find(new JsonArray(1, new JsonObject { ["a"] = 1 }), _ => false));
    }

    [Theory]
    [InlineData("/a/b/c", true)]
    [InlineData("/private/x", false)]
    [InlineData("/private/open/x", true)]
    [InlineData("/x/file.pdf", false)]
    [InlineData("/x/file.pdf?a", true)]
    [InlineData("/end", false)]
    [InlineData("/ending", true)]
    [InlineData("/any/thing", false)]
    public void Robots_rules_are_kept_to(string path, bool allowed)
    {
        var robots = RobotsTxt.Parse("Disallow: /ignored\nUser-agent: other\nDisallow: /\nUser-agent: *\nDisallow: /private\nAllow: /private/open # yes\nDisallow: /*.pdf$\nDisallow: /end$\nDisallow: /any*$\nDisallow:\nnonsense", "VeriwornBot/1.0");
        Assert.Equal(allowed, robots.IsAllowed(path));
        Assert.False(RobotsTxt.Parse("User-agent: veriwornbot\nUser-agent: x\nDisallow: /a\nCrawl-delay: 2", "VeriwornBot/1.0").IsAllowed("/a"));
    }

    [Fact]
    public void A_long_log_is_cut_short()
    {
        var log = new RunLog();
        for (var i = 0; i < 1005; i++) log.Add("line");
        Assert.EndsWith("... and 5 more lines not kept.", log.ToString().Trim());
    }

    [Fact]
    public async Task Two_companies_taking_one_address_at_the_same_moment()
    {
        using var data = new TestDatabase();
        using (var db = data.Open()) { db.Add(new Company { Name = "First", Slug = "first" }); await db.SaveChangesAsync(); }
        var o = new DbContextOptionsBuilder<VeriwornDbContext>();
        data.Configure(o);
        o.AddInterceptors(new BeforeSaving(() => { using var other = data.Open(); other.Add(new Company { Name = "Quicker", Slug = "wanted" }); other.SaveChanges(); }));
        using var mine = new VeriwornDbContext(o.Options);
        var id = await mine.Companies.Select(c => c.Id).SingleAsync();
        var saved = await new Veriworn.Services.CompanyService(mine, null!, new FakeCurrentUser("root", siteAdmin: true), new FakeClaudeKeys(), null!, null!)
            .UpdateAsync(id, new("First", null, null, null, null, null, null, null, null, null, "wanted"));
        Assert.StartsWith("Another company already uses", saved.Error!.Message);
    }
}
