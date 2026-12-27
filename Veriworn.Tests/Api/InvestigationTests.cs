using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Investigations;
using Veriworn.Services.Vision;
using Veriworn.Tests.Support;

namespace Veriworn.Tests.Api;

/// <summary>Whole analyses, started from the site and done by the background worker, with Claude's answers faked.</summary>
public sealed class InvestigationTests
{
    [Fact]
    public async Task An_analysis_studies_scans_compares_and_reports()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "one"), ("Final", "two"), (null, "three"));
        var run = await b.RunAsync();
        Assert.Equal(("Completed", "Finished."), (run.Str("status"), run.Str("statusMessage")));
        Assert.Equal((3, 3, 3, 3, 0), (run.Int("totalImages"), run.Int("scannedImages"), run.Int("candidateCount"), run.Int("comparedCount"), run.Int("failedScans")));
        Assert.Equal(3, run.GetProperty("comparisons").GetArrayLength());
        Assert.All(run.GetProperty("comparisons").EnumerateArray(), c => Assert.Equal("Match", c.Str("verdict")));
        Assert.Equal("Matched", run.GetProperty("report").Str("headline"));
        Assert.Equal((1, 3, 3, 1), (b.Asked("fingerprint"), b.Asked("scan"), b.Asked("compare"), b.Asked("report")));
        using var db = b.Site.Data.Open();
        var shirt = await db.Shirts.Include(s => s.Features).SingleAsync();
        Assert.Equal(("Leeds", "Admiral", "GRAY", null, "Short"), (shirt.Club, shirt.Manufacturer, shirt.NameOnBack, shirt.KitType, shirt.SleeveLength));
        Assert.Equal("Leeds 1974/75, made by Admiral, number 11, name Gray", shirt.ObservedKit);
        Assert.Equal(5, shirt.Features.Count);
        Assert.Contains(await db.AuditEvents.ToListAsync(), e => e is { Action: "Analysis finished", Succeeded: true });
    }

    [Fact]
    public async Task Doing_it_again_reuses_the_work_unless_started_from_scratch()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "one"), ("Semi", "two"));
        await b.RunAsync();
        var again = await b.RunAsync();
        Assert.Equal((2, 2), (again.Int("reusedScans"), again.Int("reusedComparisons")));
        Assert.Equal((2, 2), (b.Asked("scan"), b.Asked("compare")));
        // The shirt studied again: the scans still stand, the comparisons don't. The old details stay for the old reports.
        b.Vision.Answers["fingerprint"] = _ => Bench.Fingerprint(Bench.Detail("DamageOrRepair", [100, 100, 60, 60]));
        var changed = await b.RunAsync(new { reanalyse = true });
        Assert.Equal((2, 0), (changed.Int("reusedScans"), changed.Int("reusedComparisons")));
        Assert.Equal((2, 4), (b.Asked("scan"), b.Asked("compare")));
        var fresh = await b.RunAsync(new { fromScratch = true, model = "claude-opus-5-5", costCapUsd = 50 });
        Assert.Equal((0, 0), (fresh.Int("reusedScans"), fresh.Int("reusedComparisons")));
        Assert.Contains(("compare", "claude-opus-5-5"), b.Vision.Requests);
        using var db = b.Site.Data.Open();
        Assert.True(await db.ShirtFeatures.AnyAsync(f => f.Archived));
    }

    [Fact]
    public async Task Back_photos_and_players_ruled_out_on_the_scan()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "back"), ("Final", "long"), ("Final", "nobody"), ("Final", "unclear"), ("Final", "broken"));
        await b.AddPhotoAsync("Final", "picked", ShirtView.Back);
        b.Vision.Answers["scan"] = p =>
            Bench.Says(p, "Caption: back") ? Bench.Scan(Bench.Player with { ViewAngle = "Back", LogoBox = null, CrestBox = null, SponsorBox = null })
            : Bench.Says(p, "Caption: nobody") ? Bench.Scan()
            : Bench.Says(p, "Caption: broken") ? new VisionRequestException("too busy", new InvalidOperationException())
            : Bench.Says(p, "Caption: unclear") ? Bench.Scan(Bench.Player with { SquadNumber = "", IdentityMatchesTarget = "Unclear", ShirtBox = null, SleeveLength = null })
            : Bench.Says(p, "Caption: long") ? Bench.Scan(Bench.Player with { SleeveLength = "Long" }, Bench.Player with { IdentityMatchesTarget = "No", KitMatchesTarget = "No" })
            : Bench.Scan(Bench.Player);
        // A shirt with long sleeves can't be the one on a player in short sleeves; the other way round he may have a base layer.
        b.Vision.Answers["fingerprint"] = _ => Bench.Fingerprint(Bench.Detail("DamageOrRepair", [600, 330, 60, 60])) with
            { Kit = new("Leeds", "", "Home", "", "", "", "Long") };
        var run = await b.RunAsync();
        Assert.Equal((1, 2), (run.Int("failedScans"), run.Int("sleeveExcluded")));
        Assert.Contains("could not be scanned", run.GetProperty("notCompared").GetRawText());
        Assert.Contains("No player in your shirt", run.GetProperty("notCompared").GetRawText());
        Assert.Contains("sleeve length", run.GetProperty("notCompared").GetRawText());
        Assert.Equal(2, run.GetProperty("comparisons").GetArrayLength());
    }

    /// <summary>With only a front photo's details, a photo of the back has nothing to be compared with, and Claude isn't asked.</summary>
    [Fact]
    public async Task A_side_with_no_details_is_not_sent()
    {
        await using var b = await Bench.OpenAsync();
        await b.AddPhotoAsync("Final", "picked", ShirtView.Back);
        var run = await b.RunAsync();
        Assert.Equal(0, b.Asked("compare"));
        Assert.Contains("no details are recorded for the back", run.GetProperty("comparisons")[0].Str("assessment"));
    }

    [Fact]
    public async Task A_comparison_that_fails_leaves_the_photo_not_compared()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "one"));
        b.Vision.Answers["compare"] = _ => new InvalidOperationException("no answer");
        var run = await b.RunAsync();
        Assert.Equal("Completed", run.Str("status"));
        Assert.Contains("Not compared.", run.GetProperty("notCompared").GetRawText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_cost_cap_stops_the_spending(bool economy)
    {
        await using var b = await Bench.OpenAsync(new() { ["Claude:MaxParallelRequests"] = "1" }, ("Final", "one"), ("Final", "two"), ("Final", "three"));
        var run = await b.RunAsync(new { costCapUsd = 0.01, economy });
        Assert.True(run.GetProperty("costCapReached").GetBoolean());
        Assert.StartsWith("Finished early: reached the cost cap of $0.01 (", run.Str("statusMessage"));
        Assert.Contains("cost cap", run.GetProperty("notCompared").GetRawText());
        Assert.Equal(0, b.Asked("compare"));
    }

    [Fact]
    public async Task What_makes_an_analysis_fail()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "one"), ("Final", "two"));
        async Task<string?> Failure(object? options = null) { var r = await b.RunAsync(options); Assert.Equal("Failed", r.Str("status")); return r.Str("error"); }
        var study = b.Vision.Answers["fingerprint"];
        b.Vision.Answers["fingerprint"] = _ => new InvalidOperationException("Can't see it.");
        Assert.Equal("Can't see it.", await Failure());
        b.Vision.Answers["fingerprint"] = _ => Bench.Fingerprint();
        Assert.Equal("The shirt has no fingerprint features to compare.", await Failure(new { reanalyse = true }));
        b.Vision.Answers["fingerprint"] = study;
        b.Vision.Answers["scan"] = _ => new VisionRequestException("overloaded", new InvalidOperationException());
        Assert.Equal("None of the 2 photos could be scanned: overloaded", await Failure(new { reanalyse = true }));
        Assert.Equal("None of the 2 photos could be scanned: overloaded", await Failure(new { economy = true }));
        b.Vision.Answers["scan"] = _ => new OperationCanceledException();
        Assert.StartsWith("Cancelled", await Failure());
        await (await b.Http.DeleteAsync($"{Bench.Url}/settings/claude-key")).ReadAsync();
        Assert.Equal("This company has no Claude API key yet. A Company Admin can add one under Company Settings > AI.", await Failure());
    }

    [Fact]
    public async Task Economy_rules_photos_out_before_comparing()
    {
        await using var b = await Bench.OpenAsync(new() { ["Claude:BatchMinItems"] = "2" }, ("Final", "likely"), ("Final", "unlikely"), ("Final", "failing"), ("Final", "back"), ("Final", "unread"));
        b.Vision.Answers["scan"] = p => Bench.Says(p, "Caption: unread") ? new VisionRequestException("blurred", new InvalidOperationException())
            : Bench.Scan(Bench.Player with { PositionInFrame = new[] { "unlikely", "failing", "back" }.FirstOrDefault(c => Bench.Says(p, $"Caption: {c}")) ?? "likely",
                ViewAngle = Bench.Says(p, "Caption: back") ? "Back" : "Front" });
        b.Vision.Answers["prescreen"] = p => Bench.Says(p, "check: unlikely") ? new PrescreenResult("Unlikely", "other pattern")
            : Bench.Says(p, "check: failing") ? new InvalidOperationException("no") : new PrescreenResult("Likely", "same");
        var run = await b.RunAsync(new { economy = true });
        Assert.Equal("Completed", run.Str("status"));
        Assert.Equal((1, 1, 4), (run.Int("prescreenedOut"), run.Int("failedScans"), run.Int("candidateCount")));
        Assert.Contains("other pattern", run.GetProperty("notCompared").GetRawText());
        Assert.Equal(3, b.Asked("prescreen"));
        Assert.True(b.Asked("locate") > 0);   // economy scans don't keep the landmarks, so they are found first
        Assert.Contains(b.Vision.Requests, r => r is { Stage: "scan", Model: "claude-haiku-5-5" });
        // Again: the scans are reused, so nothing is left to send.
        var again = await b.RunAsync(new { economy = true });
        Assert.Equal(4, again.Int("reusedScans"));
    }

    [Fact]
    public async Task Economy_checks_everything_when_there_is_no_pattern_to_go_by()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "one"));
        b.Vision.Answers["fingerprint"] = _ => Bench.Fingerprint(Bench.Detail("DamageOrRepair", [600, 330, 60, 60]));
        b.Vision.Answers["locate"] = _ => new InvalidOperationException("no");
        Assert.Equal("Completed", (await b.RunAsync(new { economy = true })).Str("status"));
        Assert.Equal((0, 1), (b.Asked("prescreen"), b.Asked("compare")));
    }

    [Fact]
    public async Task Economy_with_only_back_photos_has_nothing_to_pre_screen()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "one"));
        b.Vision.Answers["scan"] = _ => Bench.Scan(Bench.Player with { ViewAngle = "Back" });
        Assert.Equal("Completed", (await b.RunAsync(new { economy = true })).Str("status"));
        Assert.Equal(0, b.Asked("prescreen"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_fine_check_stops_counting_what_every_shirt_has(bool landmarksFound)
    {
        await using var b = await Bench.OpenAsync(new() { ["Claude:FineCheck"] = "true" }, ("Final", "one"), ("Semi", "two"), ("Semi", "failing"));
        b.Vision.Answers["scan"] = _ => Bench.Scan(landmarksFound ? Bench.Player : Bench.Player with { LogoBox = null, CrestBox = null, SponsorBox = null });
        if (!landmarksFound) b.Vision.Answers["locate"] = _ => new LocateResult([], [], []);
        var check = b.Vision.Answers["finecheck"];
        b.Vision.Answers["finecheck"] = p => Bench.Says(p, "Caption: failing") ? new InvalidOperationException("no") : check(p);
        var run = await b.RunAsync();
        Assert.Equal("Completed", run.Str("status"));
        Assert.Equal(3, b.Asked("finecheck"));
        Assert.Equal(landmarksFound ? 0 : 3, b.Asked("locate"));
        using var db = b.Site.Data.Open();
        Assert.Contains(await db.FeatureFindings.ToListAsync(), f => f.Observation.StartsWith(InvestigationRunner.KitControlMark));
    }

    [Fact]
    public async Task The_fine_check_keeps_to_the_cost_cap_and_needs_something_to_check()
    {
        await using var b = await Bench.OpenAsync(new() { ["Claude:FineCheck"] = "true" }, ("Final", "one"));
        var run = await b.RunAsync(new { costCapUsd = 0.02 });
        Assert.Equal(("Finished early: reached the cost cap of $0.02. Run it again with a higher cap to check the rest; finished work is reused.", 0), (run.Str("statusMessage"), b.Asked("finecheck")));
        b.Vision.Answers["fingerprint"] = _ => Bench.Fingerprint(Bench.Detail("MudOrStain", [600, 330, 60, 60]));
        Assert.Equal("Completed", (await b.RunAsync(new { reanalyse = true })).Str("status"));
        Assert.Equal(0, b.Asked("finecheck"));
    }

    /// <summary>Boxes given in a picture's pixels, or nowhere: asked once more, and the better answer is kept.</summary>
    [Fact]
    public async Task Details_with_no_place_are_asked_for_again()
    {
        await using var b = await Bench.OpenAsync();
        using (var db = b.Site.Data.Open())
        {
            db.Add(new ShirtFeature { ShirtId = b.Shirt, CreatedByUser = true, Category = FeatureCategory.MudOrStain, Region = "hem", Description = "by hand" });
            await db.SaveChangesAsync();
        }
        var asked = 0;
        b.Vision.Answers["fingerprint"] = p =>
        {
            Assert.True(Bench.Says(p, "do not repeat them") && Bench.Says(p, "after washing"));
            return Bench.Fingerprint(Bench.Detail("Nonsense", ++asked == 1 ? [5000, 5000, 9000, 9000] : [100, 100, 50, 50], permanence: "Nonsense")) with { FrontLandmarks = null, PhotographyGaps = "" };
        };
        await (await b.Http.PostAsync($"{Bench.Url}/shirts/{b.Shirt}/fingerprint", null)).ReadAsync();
        Assert.Equal(2, asked);
        using var after = b.Site.Data.Open();
        var f = await after.ShirtFeatures.SingleAsync(x => !x.CreatedByUser);
        Assert.Equal((FeatureCategory.Other, Permanence.SemiPermanent, "100,100,50,50"), (f.Category, f.Permanence, f.RefBox));
        Assert.Null((await after.Shirts.SingleAsync()).LandmarksJson);
    }

    [Fact]
    public async Task A_finished_report_is_rewritten_without_the_games_left_out()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "one"), ("Semi", "two"));
        var id = (await b.RunAsync()).Int("id");
        await b.Http.PutJsonAsync($"{Bench.Url}/runs/{id}/builder", new { excludedGames = new object[] { "Semi (1975-05-28)", 5 } });
        string? sent = null;
        b.Vision.Answers["report"] = p => { sent = p[0].Text; return new ReportResult("Again", "", [], [], []); };
        Assert.Equal(0.01m, (await b.Http.PostJsonAsync($"{Bench.Url}/runs/{id}/rewrite-report")).GetProperty("costUsd").GetDecimal());
        Assert.Contains("excluded 1 game(s)", sent);
        Assert.DoesNotContain("Semi", sent);
        using var db = b.Site.Data.Open();
        await db.Runs.ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, RunStatus.Failed));
        Assert.Equal("Only a finished report can be rewritten.", (await b.Http.PostAsync($"{Bench.Url}/runs/{id}/rewrite-report", null).RefusedAsync()).Message);
    }
}
