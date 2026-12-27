using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Mws;
using Veriworn.Services.Models.Data;
using Veriworn.SizeScraper;
using Veriworn.Tests.Support;

namespace Veriworn.Tests;

/// <summary>The shirt-size spider against a made-up site. One class, because only one spider may run at a time in a process.</summary>
public sealed class SizeSpiderTests : IDisposable
{
    private const string Site = "https://shop.test";
    private readonly TestDatabase data = new();
    private readonly FakeWeb web = new();
    private readonly List<TimeSpan> waits = [];
    public void Dispose() => data.Dispose();

    private static SpiderOptions Options(int? maxPages = null) => new() { BaseUrl = Site, SourceName = "shop", MaxPages = maxPages, MaxConsecutiveFailures = 2, MinDelaySeconds = 0, MaxDelaySeconds = 0 };
    private SizeSpider Spider(VeriwornDbContext db, SpiderOptions o) => new(db, o) { Handler = web, Delay = (t, ct) => { waits.Add(t); ct.ThrowIfCancellationRequested(); return Task.CompletedTask; } };

    private async Task<ScrapeRun> RunAsync(bool fromScratch = false, int? maxPages = null, CancellationToken ct = default)
    {
        using var db = data.Open();
        return (await Spider(db, Options(maxPages)).RunAsync(fromScratch, "me", ct))!;
    }

    private static string Sitemap(params (string Path, string? Changed)[] pages) =>
        $"<urlset>{string.Concat(pages.Select(p => $"<url><loc>{(p.Path.StartsWith('/') ? Site : "")}{p.Path}</loc>{(p.Changed is null ? "" : $"<lastmod>{p.Changed}</lastmod>")}</url>"))}<url><lastmod>x</lastmod></url></urlset>";

    /// <summary>A product page as the site makes them: its data as a flat list, each value held by its place in it.</summary>
    private static string Page(object product)
    {
        var flat = new List<object?>();
        int Put(JsonElement e)
        {
            var at = flat.Count;
            flat.Add(null);
            flat[at] = e.ValueKind switch
            {
                JsonValueKind.Object => e.EnumerateObject().ToDictionary(p => p.Name, p => Put(p.Value)),
                JsonValueKind.Array => e.EnumerateArray().Select(Put).ToArray(),
                _ => e,
            };
            return at;
        }
        Put(JsonSerializer.SerializeToElement(product));
        return $"""<html><script type="application/json" id="__NUXT_DATA__">{JsonSerializer.Serialize(flat)}</script></html>""";
    }

    private static object Shirt(string id, string player, string size = "L", string? team = "Arsenal", string? country = "England", string? type = "Football shirt", string sport = "Football") => new
    {
        page = new[] { new { id, slug = id, type, name = $"{player} | {team}", details = new Dictionary<string, string?> { ["Size"] = size, ["Team"] = team, ["Match"] = "Arsenal v Spurs", ["Stage"] = "Final", ["League"] = "FA Cup", ["Season"] = "03/04" },
            fixtureDate = "2004-05-15T14:00:00Z", categories = new object[] { Category("team", team), Category("country", country), Category("sport", sport) } } },
    };
    private static object Category(string type, string? name) => new { externalReference = new { type }, canonicalName = name };

    private void Shop(params (string Path, string? Changed)[] pages) => web
        .On("/robots.txt", $"User-agent: *\nDisallow: /product/hidden\nCrawl-delay: 5\nSitemap: {Site}/index.xml", type: "text/plain")
        .On("/index.xml", $"<sitemapindex><sitemap><loc>{Site}/sitemap-products-live.xml</loc></sitemap><sitemap><loc>{Site}/sitemap-news.xml</loc></sitemap></sitemapindex>")
        .On("/sitemap-products-live.xml", Sitemap(pages));

    [Fact]
    public async Task Shirts_are_read_once_and_updated_when_they_change()
    {
        Shop(("/product/a", "2024-01-01"), ("/product/b", null), ("/product/rugby", null), ("/product/hidden", null), ("/product/gone", null), ("/about", null), ("nonsense", null), ("https://elsewhere.test/product/x", null));
        web.On("/product/a", Page(Shirt("a", "Thierry Henry"))).On("/product/b", Page(Shirt("b", "Thierry  HENRY", team: "Arsenal", country: null)))
            .On("/product/rugby", Page(Shirt("r", "Jonny", type: "Rugby shirt")));
        var run = await RunAsync();
        Assert.Equal((ScrapeRunStatus.Completed, 2, 4, 6), (run.Status, run.RecordsAdded, run.PagesSkipped, run.PagesFinished));
        Assert.Contains(waits, w => w > TimeSpan.FromSeconds(4));   // Crawl-delay is kept to
        Assert.DoesNotContain(web.Requests, r => r.Path is "/product/hidden" or "/product/x");
        using (var db = data.Open())
        {
            var player = Assert.Single(await db.Players.ToListAsync());
            Assert.Equal("Thierry Henry", player.Name);
            var size = await db.PlayerShirtSizes.Include(s => s.Team!.Country).Include(s => s.Competition).FirstAsync(s => s.SourceKey == "a");
            Assert.Equal(("Arsenal", "England", "FA Cup", "Final", new DateOnly(2004, 5, 15)), (size.Team!.Value, size.Team.Country!.Value, size.Competition!.Value, size.Stage, size.Date));
        }
        // From scratch: every page again. One has changed, one hasn't.
        web.On("/product/a", Page(Shirt("a", "Thierry Henry", "XL", team: "England", country: "Arsenal")));
        var again = await RunAsync(fromScratch: true);
        Assert.Equal((0, 1, 1), (again.RecordsAdded, again.RecordsUpdated, again.RecordsUnchanged));
        // Only what the sitemap says is new since.
        Shop(("/product/a", "2030-01-01"), ("/product/b", null));
        Assert.True((await RunAsync()).PagesFetched >= 1);
    }

    [Fact]
    public async Task It_stops_at_the_page_limit_and_carries_on_later()
    {
        Shop(("/product/a", null), ("/product/b", null));
        web.On("/product/a", Page(Shirt("a", "One"))).On("/product/b", Page(Shirt("b", "Two")));
        var first = await RunAsync(maxPages: 1);
        Assert.Equal((ScrapeRunStatus.Stopped, 1), (first.Status, first.PagesFetched));
        Assert.Equal((ScrapeRunStatus.Completed, 1), ((await RunAsync()).Status, 1));
    }

    [Fact]
    public async Task It_gives_up_when_pages_keep_failing()
    {
        Shop(("/product/a", null), ("/product/b", null), ("/product/c", null), ("/product/d", null));
        web.On("/product/a", "bad", HttpStatusCode.BadGateway).On("/product/b", () => throw new HttpRequestException("no route"));
        var run = await RunAsync();
        Assert.Equal((ScrapeRunStatus.Failed, 2, "2 pages failed in a row; stopping. Start again later to carry on."), (run.Status, run.PagesFailed, run.StopReason));
        Assert.Contains("Backing off for 120s", run.Log);
        // Next time the failed ones are tried again. A page that can't be read counts as failed too.
        web.On("/product/a", Page(Shirt("a", "One"))).On("/product/b", """<script id="__NUXT_DATA__">{oops</script>""").On("/product/c", "teapot", (HttpStatusCode)418).On("/product/d", "x");
        var next = await RunAsync();
        Assert.Contains("couldn't read", (await data.Open().ScrapePages.SingleAsync(p => p.Url.EndsWith("/b"))).Note);
        Assert.True(next.PagesFailed >= 2);
    }

    [Fact]
    public async Task It_slows_down_when_asked_and_stops_when_told_no()
    {
        Shop(("/product/a", null));
        HttpResponseMessage Busy(Action<HttpResponseMessage>? set = null) { var r = FakeWeb.Answer("slow", HttpStatusCode.TooManyRequests); set?.Invoke(r); return r; }
        web.On("/product/a", () => Busy(r => r.Headers.RetryAfter = new(TimeSpan.FromHours(5))), () => Busy(r => r.Headers.RetryAfter = new(DateTimeOffset.UtcNow.AddMinutes(3))),
            () => Busy(r => r.Headers.RetryAfter = new(DateTimeOffset.UtcNow.AddMinutes(-3))), () => FakeWeb.Answer(Page(Shirt("a", "One"))));
        Assert.Equal(ScrapeRunStatus.Completed, (await RunAsync()).Status);
        Assert.Contains(TimeSpan.FromHours(1), waits);   // never longer than an hour
        Assert.Contains(TimeSpan.FromSeconds(30), waits);
        foreach (var (answer, says) in new (Func<HttpResponseMessage>, string)[]
        {
            (() => Busy(), "kept answering 429"), (() => FakeWeb.Answer("no", HttpStatusCode.Forbidden), "403"),
            (() => FakeWeb.Answer("<title>Just a moment</title>", HttpStatusCode.ServiceUnavailable), "bot challenge"),
            (() => { var r = FakeWeb.Answer("x"); r.Headers.Add("cf-mitigated", "challenge"); return r; }, "bot challenge"),
        })
        {
            web.On("/product/a", answer);
            var run = await RunAsync(fromScratch: true);
            Assert.Equal(ScrapeRunStatus.Blocked, run.Status);
            Assert.Contains(says, run.StopReason);
        }
    }

    [Fact]
    public async Task What_it_needs_before_it_starts()
    {
        Assert.Contains("No product sitemaps", (await RunAsync()).StopReason);   // no robots.txt, and no sitemap index
        web.On("/robots.txt", "", HttpStatusCode.InternalServerError);
        Assert.StartsWith("robots.txt answered 500", (await RunAsync()).StopReason);
        web.On("/robots.txt", "").On("/sitemap_index.xml", $"<x><sitemap><loc>{Site}/sitemap-products-live.xml</loc></sitemap></x>");
        Assert.Contains("answered 404; skipped this time", (await RunAsync()).Log);
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        Assert.Equal(ScrapeRunStatus.Stopped, (await RunAsync(ct: stop.Token)).Status);
    }

    [Fact]
    public async Task Only_one_run_at_a_time_and_dead_ones_are_noticed()
    {
        using var db = data.Open();
        var dead = new ScrapeRun { Status = ScrapeRunStatus.Running, HeartbeatUtc = DateTime.UtcNow.AddHours(-1) };
        var alive = new ScrapeRun { Status = ScrapeRunStatus.Running, HeartbeatUtc = DateTime.UtcNow };
        db.AddRange(dead, alive);
        await db.SaveChangesAsync();
        Assert.Null(await Spider(db, Options()).RunAsync(false, null, default));
        using var after = data.Open();
        Assert.Equal(ScrapeRunStatus.Failed, (await after.ScrapeRuns.FindAsync(dead.RunId))!.Status);
        Assert.Equal(ScrapeRunStatus.Running, (await after.ScrapeRuns.FindAsync(alive.RunId))!.Status);
    }

    /// <summary>When a page's record can't be saved, the run itself is still recorded, with why.</summary>
    [Fact]
    public async Task A_run_is_recorded_even_when_the_last_page_cannot_be_saved()
    {
        Shop(("/product/a", null));
        web.On("/product/a", () =>
        {
            using var other = data.Open();
            other.Database.ExecuteSqlRaw("CREATE TRIGGER no_sizes BEFORE INSERT ON PlayerShirtSizes BEGIN SELECT RAISE(ABORT, 'disk full'); END");
            return FakeWeb.Answer(Page(Shirt("a", "One")));
        });
        var run = await RunAsync();
        Assert.Equal(ScrapeRunStatus.Failed, run.Status);
        Assert.StartsWith("Saving the last page failed", run.LastError);
        Assert.Equal(ScrapeRunStatus.Failed, (await data.Open().ScrapeRuns.SingleAsync()).Status);
    }

    [Fact]
    public async Task The_api_runs_it_in_the_background()
    {
        var services = new ServiceCollection().AddDbContext<VeriwornDbContext>(data.Configure).BuildServiceProvider();
        using var life = new FakeLifetime();
        SpiderJob Job(IServiceProvider s) => new(s.GetRequiredService<IServiceScopeFactory>(), Microsoft.Extensions.Options.Options.Create(new SpiderOptions { BaseUrl = "http://127.0.0.1:1", MinDelaySeconds = 0, MaxDelaySeconds = 0 }), life, NullLogger<SpiderJob>.Instance);
        var job = Job(services);
        Assert.False(job.Stop());
        Assert.True(job.Start(true, 5, "me"));
        Assert.True(job.IsRunning);
        Assert.False(job.Start(true, 5, "me"));
        Assert.True(job.Stop());
        for (var i = 0; i < 200 && job.IsRunning; i++) await Task.Delay(50);
        Assert.False(job.IsRunning);
        using var db = data.Open();
        db.Add(new ScrapeRun { Status = ScrapeRunStatus.Running, HeartbeatUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();
        await job.MarkDeadRunsAsync();
        Assert.True(job.Start(false, null, "me"));   // refused by the one already going, quietly
        for (var i = 0; i < 200 && job.IsRunning; i++) await Task.Delay(50);
        Assert.Equal(1, await db.ScrapeRuns.CountAsync(r => r.Status == ScrapeRunStatus.Running));
        var broken = Job(new ServiceCollection().BuildServiceProvider());
        Assert.True(broken.Start(false, null, null));   // no database: logged
        for (var i = 0; i < 200 && broken.IsRunning; i++) await Task.Delay(50);
        Assert.False(broken.IsRunning);
    }

    [Fact]
    public async Task The_console_app()
    {
        var (said, errors) = (new StringWriter(), new StringWriter());
        async Task<int> Command(IDictionary<string, string?>? settings, params string[] args) =>
            await new ScraperCommand(said, errors, _ => data.Open(), Spider).RunAsync(args, new ConfigurationBuilder().AddInMemoryCollection(settings ?? new Dictionary<string, string?>()).Build(), default);
        var connected = new Dictionary<string, string?> { ["ConnectionStrings:Default"] = "x", ["SizeSpider:BaseUrl"] = Site, ["SizeSpider:SourceName"] = "shop" };
        Assert.Equal((0, 2, 2, 2, 2), (await Command(null, "--help"), await Command(null, "--what"), await Command(null, "--max-pages"), await Command(null, "--max-pages", "x"), await Command(null)));
        Assert.Contains("--max-pages needs a value.", errors.ToString());
        Shop(("/product/a", null));
        web.On("/product/a", Page(Shirt("a", "One")));
        Assert.Equal(0, await Command(connected, "--from-scratch", "--max-pages", "9", "--min-delay", "0", "--max-delay", "1", "--connection", "y"));
        Assert.Contains("1 records added", said.ToString());
        var file = Path.GetTempFileName();
        Assert.Equal(0, await Command(connected, "--export", file));
        Assert.Contains("One", await File.ReadAllTextAsync(file));
        File.Delete(file);
        web.On("/robots.txt", "", HttpStatusCode.Forbidden);
        Assert.Equal(1, await Command(connected));
        using (var db = data.Open()) { db.Add(new ScrapeRun { Status = ScrapeRunStatus.Running, HeartbeatUtc = DateTime.UtcNow }); await db.SaveChangesAsync(); }
        Assert.Equal(1, await Command(connected));
        using (var db = data.Open()) await db.Database.ExecuteSqlRawAsync("DELETE FROM __EFMigrationsHistory");
        Assert.Equal(1, await Command(connected));
        Assert.Contains("not up to date", errors.ToString());
        using (var sql = ScraperCommand.SqlServer("Server=none")) Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", sql.Database.ProviderName);
        Assert.Equal(0, await (Task<int>)typeof(ScraperCommand).Assembly.GetTypes().Single(t => t.Name == "Program")
            .GetMethod("<Main>$", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.Invoke(null, [new[] { "--help" }])!);
    }
}
