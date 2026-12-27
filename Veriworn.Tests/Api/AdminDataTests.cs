using System.Net;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Tests.Support;

namespace Veriworn.Tests.Api;

/// <summary>The shirt-size records and the spider that collects them.</summary>
public sealed class AdminDataTests(TwoCompanies two) : IClassFixture<TwoCompanies>
{
    private const string Url = "/api/admin/data";

    private async Task<(int Player, int Size, int Team, int Cup, int Source, int Run)> SeedAsync()
    {
        using var db = two.Site.Data.Open();
        if (await db.DataSources.AnyAsync())
        {
            var s = await db.PlayerShirtSizes.OrderBy(x => x.SizeId).FirstAsync();
            return (s.PlayerId, s.SizeId, s.TeamId!.Value, s.CompetitionId!.Value, s.SourceId, s.RunId!.Value);
        }
        var country = new LookupValue { Kind = LookupKind.ClubCountry, Value = "Dataland", IsCountry = true };
        var team = new LookupValue { Kind = LookupKind.ClubCountry, Value = "Data FC", Country = country };
        var cup = new LookupValue { Kind = LookupKind.Competition, Value = "Data Cup" };
        var source = new DataSource { Name = "mws.test", BaseUrl = "https://mws.test" };
        var player = new Player { Name = "Zoë Smith", NormalizedName = Veriworn.Core.Helpers.NameKey.Normalize("Zoë Smith") };
        var run = new ScrapeRun { Status = ScrapeRunStatus.Completed, Log = "the log" };
        db.AddRange(country, team, cup, source, player, run, new ScrapeRun { Status = ScrapeRunStatus.Stopped });
        await db.SaveChangesAsync();
        db.AddRange(new PlayerShirtSize { Player = player, Size = "L", Team = team, Competition = cup, Source = source, SourceKey = "a", Game = "=HYPERLINK(\"x\")", Season = "24/25", Date = new DateOnly(2025, 1, 2), RunId = run.RunId },
            new PlayerShirtSize { Player = player, Size = "XL", Source = source, SourceKey = "b", Game = "A, B", Stage = "x\"y" },
            new ScrapePage { SourceId = source.SourceId, Url = "https://mws.test/product/1", Status = ScrapePageStatus.Done },
            new ScrapePage { SourceId = source.SourceId, Url = "https://mws.test/product/2", Status = ScrapePageStatus.Failed, Note = "broken" });
        await db.SaveChangesAsync();
        return (player.PlayerId, (await db.PlayerShirtSizes.SingleAsync(s => s.SourceKey == "a")).SizeId, team.Id, cup.Id, source.SourceId, run.RunId);
    }

    [Fact]
    public async Task Lists_can_be_searched_and_sorted()
    {
        var s = await SeedAsync();
        async Task<int> Total(string path) => (await two.Root.GetJsonAsync($"{Url}/{path}")).Int("total");
        foreach (var (list, sorts) in new[] { ("players", "records,createdUtc,name"), ("sizes", "player,size,team,competition,season,game,source,date,none"),
            ("sources", "records,name"), ("runs", "x"), ("pages", "fetchedUtc,status,x") })
            foreach (var sort in sorts.Split(','))
                foreach (var desc in new[] { "true", "false" })
                    Assert.True(await Total($"{list}?sortBy={sort}&descending={desc}&page=0&pageSize=9999") > 0, $"{list} {sort}");
        Assert.Equal(1, await Total("players?search=zoe"));
        Assert.Equal(1, await Total("sizes?search=Data%20Cup"));
        Assert.Equal(1, await Total($"sizes?playerId={s.Player}&teamId={s.Team}&competitionId={s.Cup}&sourceId={s.Source}&runId={s.Run}"));
        Assert.Equal(1, await Total("sources?search=mws"));
        Assert.Equal(1, await Total("pages?search=broken&status=Failed"));
        var player = (await two.Root.GetJsonAsync($"{Url}/players?search=zoe")).GetProperty("items")[0];
        Assert.Equal("""["L","XL"] ["Data FC"]""", $"{player.GetProperty("sizes").GetRawText()} {player.GetProperty("teams").GetRawText()}");
        Assert.Equal("the log", (await two.Root.GetJsonAsync($"{Url}/runs/{s.Run}")).Str("log"));
        Assert.Equal(404, (await two.Root.GetAsync($"{Url}/runs/9999").RefusedAsync()).Status);
        Assert.Equal(2, (await two.Root.GetJsonAsync($"{Url}/summary")).Int("records"));
    }

    /// <summary>Text from another website goes into the file, so none of it may be a formula Excel would run.</summary>
    [Fact]
    public async Task The_export_opens_safely_in_a_spreadsheet()
    {
        await SeedAsync();
        var response = await two.Root.GetAsync($"{Url}/sizes/export");
        var csv = await response.Content.ReadAsStringAsync();
        Assert.StartsWith("player-shirt-sizes-", response.Content.Headers.ContentDisposition!.FileName!.Trim('"'));
        Assert.Contains("\"'=HYPERLINK(\"\"x\"\")\"", csv);
        Assert.Contains("\"A, B\"", csv);
        Assert.Contains("\"x\"\"y\"", csv);
        Assert.Contains("Data FC,Dataland,Data Cup", csv);
    }

    [Fact]
    public async Task Players_can_be_added_renamed_and_deleted()
    {
        var s = await SeedAsync();
        Task<(int, string)> No(HttpMethod m, string path, object? body = null) =>
            two.Root.SendAsync(new HttpRequestMessage(m, $"{Url}/{path}") { Content = body is null ? null : Json.Body(body) }).RefusedAsync();
        foreach (var (method, path) in new[] { (HttpMethod.Post, "players"), (HttpMethod.Put, $"players/{s.Player}") })
        {
            Assert.Equal("Name is required.", (await No(method, path, new { name = " " })).Item2);
            Assert.StartsWith("Name can be at most", (await No(method, path, new { name = new string('x', 151) })).Item2);
        }
        var id = (await two.Root.PostJsonAsync($"{Url}/players", new { name = "New One" })).Int("id");
        Assert.Contains("already exists", (await No(HttpMethod.Post, "players", new { name = "new  one" })).Item2);
        Assert.StartsWith("Another player is already called", (await No(HttpMethod.Put, $"players/{id}", new { name = "Zoe Smith" })).Item2);
        Assert.Equal(404, (await No(HttpMethod.Put, "players/9999", new { name = "x" })).Item1);
        await two.Root.PutJsonAsync($"{Url}/players/{id}", new { name = "Newer One" });
        Assert.Contains("2 player shirt-size record(s)", (await No(HttpMethod.Delete, $"players/{s.Player}")).Item2);
        Assert.Equal(404, (await No(HttpMethod.Delete, "players/9999")).Item1);
        await (await two.Root.DeleteAsync($"{Url}/players/{id}")).ReadAsync();
        Assert.Equal(404, (await No(HttpMethod.Delete, "sizes/9999")).Item1);
        using var db = two.Site.Data.Open();
        var spare = new PlayerShirtSize { PlayerId = s.Player, Size = "S", SourceId = s.Source, SourceKey = "spare", Date = null };
        db.Add(spare);
        await db.SaveChangesAsync();
        await (await two.Root.DeleteAsync($"{Url}/sizes/{spare.SizeId}")).ReadAsync();
    }

    [Fact]
    public async Task The_spider_is_started_and_stopped()
    {
        await SeedAsync();
        Task<(int, string)> No(string path, object body) => two.Root.PostAsync($"{Url}/spider/{path}", body).RefusedAsync();
        Assert.StartsWith("The spider isn't running", (await No("stop", new { })).Item2);
        Assert.Equal("The page limit can't be negative.", (await No("start", new { maxPages = -1 })).Item2);
        await two.Root.PostJsonAsync($"{Url}/spider/start", new { fromScratch = true, maxPages = 3 });
        Assert.Equal((true, 3, "root@test.local"), two.Site.Spider.Started);
        Assert.StartsWith("The spider is already running (here", (await No("start", new { })).Item2);
        var status = await two.Root.GetJsonAsync($"{Url}/spider");
        Assert.True(status.GetProperty("runningHere").GetBoolean());
        Assert.Equal((2, 1), (status.Int("pagesTotal"), status.Int("pagesFailed")));
        await two.Root.PostJsonAsync($"{Url}/spider/stop");
        Assert.True(two.Site.Spider.DeadRunChecks > 0);
    }
}
