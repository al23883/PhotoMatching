using System.IO.Compression;
using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Storage;
using Veriworn.Services.Vision;
using Veriworn.Tests.Support;

namespace Veriworn.Tests.Api;

/// <summary>Results: the examiner's decisions, the evidence pack, and the AI's wording.</summary>
public sealed class ResultPagesTests
{
    private static string Finding(int comparison, int feature, string what) => $"{Bench.Url}/comparisons/{comparison}/findings/{feature}/{what}";

    [Fact]
    public async Task Starting_an_analysis_needs_the_right_things()
    {
        await using var b = await Bench.OpenAsync();
        Task<(int, string)> No(object body) => b.Http.PostAsync($"{Bench.Url}/runs", body).RefusedAsync();
        Assert.StartsWith("Unknown library", (await No(new { shirtId = b.Shirt, libraryId = 999 })).Item2);
        Assert.StartsWith("Unknown AI model", (await No(new { shirtId = b.Shirt, libraryId = b.Library, model = "gpt" })).Item2);
        using (var db = b.Site.Data.Open())
        {
            db.Add(new InvestigationRun { CompanyId = b.Company, ShirtId = b.Shirt, LibraryId = b.Library, Status = RunStatus.Scanning });
            db.Add(new Shirt { CompanyId = b.Company, Title = "No photos" });
            await db.SaveChangesAsync();
            await db.Shirts.Where(s => s.Id == b.Shirt).ExecuteUpdateAsync(s => s.SetProperty(x => x.Notes, " "));
        }
        Assert.Equal(400, (await No(new { shirtId = b.Shirt, libraryId = b.Library })).Item1);
        Assert.Equal(400, (await b.Http.PostAsync($"{Bench.Url}/shirts/{b.Shirt}/fingerprint", null).RefusedAsync()).Status);
        Assert.StartsWith("Upload reference photos", (await No(new { shirtId = b.Shirt + 1, libraryId = b.Library })).Item2);
        var run = (await b.Http.GetJsonAsync($"{Bench.Url}/runs"))[0].Int("id");
        Assert.Equal("Run is still in progress.", (await b.Http.DeleteAsync($"{Bench.Url}/runs/{run}").RefusedAsync()).Message);
        Assert.StartsWith("The evidence pack is ready once", (await b.Http.GetAsync($"{Bench.Url}/runs/{run}/evidence-pack").RefusedAsync()).Message);
        foreach (var no in new[] { b.Http.GetAsync($"{Bench.Url}/runs/999"), b.Http.GetAsync($"{Bench.Url}/runs/999/builder"), b.Http.DeleteAsync($"{Bench.Url}/runs/999"), b.Http.PutAsync($"{Bench.Url}/runs/999/builder", new { }) })
            Assert.Equal(404, (await no.RefusedAsync()).Status);
    }

    [Fact]
    public async Task A_run_from_start_to_deleted()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "=one"), ("Semi", "two"));
        var id = (await b.RunAsync()).Int("id");
        Assert.Equal("null", await b.Http.GetStringAsync($"{Bench.Url}/runs/{id}/builder"));
        Assert.Equal("Invalid report builder data.", (await b.Http.PutAsync($"{Bench.Url}/runs/{id}/builder", new StringContent("{")).RefusedAsync()).Message);
        Assert.StartsWith("The report is too large", (await b.Http.PutAsync($"{Bench.Url}/runs/{id}/builder", new StringContent(new string('1', 5_000_001))).RefusedAsync()).Message);
        await b.Http.PutJsonAsync($"{Bench.Url}/runs/{id}/builder", new { a = 1 });
        Assert.Equal("""{"a":1}""", await b.Http.GetStringAsync($"{Bench.Url}/runs/{id}/builder"));
        var response = await b.Http.GetAsync($"{Bench.Url}/runs/{id}/evidence-pack");
        using var zip = new ZipArchive(await response.Content.ReadAsStreamAsync());
        Assert.Equal(["README.txt", "photos.csv", "findings.csv", "fingerprint.csv", "report.json"], zip.Entries.Take(5).Select(e => e.FullName));
        Assert.Equal(4, zip.Entries.Count(e => e.FullName.EndsWith(".jpg")));
        using (var csv = new StreamReader(zip.GetEntry("photos.csv")!.Open())) Assert.Contains("\"'=one\"", await csv.ReadToEndAsync());
        Assert.Equal(1, (await b.Http.GetJsonAsync($"{Bench.Url}/runs?shirtId={b.Shirt}")).GetArrayLength());
        await (await b.Http.DeleteAsync($"{Bench.Url}/runs/{id}")).ReadAsync();
        Assert.Equal(0, (await b.Http.GetJsonAsync($"{Bench.Url}/runs")).GetArrayLength());
    }

    [Fact]
    public async Task The_examiner_decides()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "one"), ("Semi", "two"));
        var run = await b.RunAsync();
        var comparisons = run.GetProperty("comparisons").EnumerateArray().ToList();
        var (c, d) = (comparisons[0].Int("id"), comparisons[1].Int("id"));
        var f = comparisons[0].GetProperty("findings")[0].Int("shirtFeatureId");
        Task<JsonElement> Decide(int comparison, object review) => b.Http.PutJsonAsync($"{Bench.Url}/comparisons/{comparison}/review", review);
        Assert.Equal(400, (await b.Http.PutAsync($"{Bench.Url}/comparisons/{c}/review", new { review = 9 }).RefusedAsync()).Status);
        await Decide(c, new { review = "Rejected", note = "no" });
        await Decide(d, new { review = "Confirmed" });
        var accuracy = await b.Http.GetJsonAsync($"{Bench.Url}/accuracy");
        Assert.Equal((2, 1, 1, 1), (accuracy.Int("reviewed"), accuracy.Int("confirmed"), accuracy.Int("rejected"), accuracy.GetProperty("asReported").Int("falseMatches")));
        Assert.Equal("Bench (bench@test.local)".ToLower(), accuracy.GetProperty("disagreements")[0].Str("reviewedBy")!.ToLower());
        using (var db = b.Site.Data.Open()) await db.Users.ExecuteUpdateAsync(s => s.SetProperty(u => u.DisplayName, " "));
        await Decide(c, new { review = "Rejected" });
        await Decide(d, new { review = "Unreviewed" });

        // One detail: the answer, the words, the circle.
        await b.Http.PutJsonAsync(Finding(c, f, "text"), new { description = "a tear", observation = "my words" });
        var changed = await b.Http.PutJsonAsync(Finding(c, f, "review"), new { rejected = false, answer = "NoMatch" });
        Assert.StartsWith("This detail looks different", changed.Str("observation"));
        await b.Http.PutJsonAsync(Finding(c, f, "review"), new { rejected = true });
        await b.Http.PutJsonAsync(Finding(c, f, "review"), new { rejected = false, answer = "Match" });
        Assert.Equal("Say what the detail is.", (await b.Http.PutAsync(Finding(c, f, "text"), new { description = " " }).RefusedAsync()).Message);
        Assert.Equal("same", (await b.Http.PutJsonAsync(Finding(c, f, "text"), new { observation = "same" })).Str("observation"));
        foreach (var side in new[] { "match", "shirt" }) await b.Http.PutJsonAsync(Finding(c, f, "box"), new { side, box = new[] { 10, 10, 50, 50 } });
        Assert.Equal("Side must be match or shirt.", (await b.Http.PutAsync(Finding(c, f, "box"), new { side = "x", box = new[] { 10, 10, 50, 50 } }).RefusedAsync()).Message);
        Assert.StartsWith("The circle must be inside", (await b.Http.PutAsync(Finding(c, f, "box"), new { side = "match", box = new[] { 10, 10, 5000, 50 } }).RefusedAsync()).Message);
        foreach (var (what, body) in new (string, object)[] { ("text", new { observation = "" }), ("review", new { rejected = true }), ("box", new { side = "match", box = new[] { 1, 1, 50, 50 } }), ("box", new { side = "shirt", box = new[] { 1, 1, 50, 50 } }) })
            Assert.Equal(404, (await b.Http.PutAsync(Finding(c, 9999, what), body).RefusedAsync()).Status);
        Assert.Equal(404, (await b.Http.PostAsync(Finding(c, 9999, "rewrite"), null).RefusedAsync()).Status);
        Assert.Equal(404, (await b.Http.PostAsync(Finding(9999, f, "rewrite"), null).RefusedAsync()).Status);
    }

    [Fact]
    public async Task The_ai_rewords_a_detail()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "one"));
        var c = (await b.RunAsync()).GetProperty("comparisons")[0];
        var (id, f) = (c.Int("id"), c.GetProperty("findings")[0].Int("shirtFeatureId"));
        async Task<string?> Rewrite(object? answer)
        {
            b.Vision.Answers["rewrite"] = _ => answer;
            return (await b.Http.PostAsync(Finding(id, f, "rewrite"), null).RefusedAsync()).Message;
        }
        b.Vision.Answers["rewrite"] = _ => new FindingRewriteResult(" The tear matches. ", true);
        Assert.Equal("The tear matches.", (await b.Http.PostJsonAsync(Finding(id, f, "rewrite"))).Str("observation"));
        Assert.StartsWith("The AI sent back no text", await Rewrite(new FindingRewriteResult(" ", true)));
        Assert.StartsWith("The AI's answer couldn't be read", await Rewrite("not json"));
        Assert.Equal("Refused.", await Rewrite(new VisionRefusedException("Refused.")));
        await b.Http.PutJsonAsync(Finding(id, f, "review"), new { rejected = false, answer = "CantSee" });
        Assert.StartsWith("Choose Match", await Rewrite(null));
        await b.Http.PutJsonAsync(Finding(id, f, "review"), new { rejected = false, answer = "Match" });
        using (var db = b.Site.Data.Open()) await db.ShirtFeatures.ExecuteUpdateAsync(s => s.SetProperty(x => x.RefImageId, (int?)null));
        Assert.StartsWith("This detail has no photo", await Rewrite(null));
        Assert.Equal(404, (await b.Http.PutAsync(Finding(id, f, "box"), new { side = "shirt", box = new[] { 1, 1, 50, 50 } }).RefusedAsync()).Status);
    }
}
