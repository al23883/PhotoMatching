using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Tests.Support;

namespace Veriworn.Tests.Api;

/// <summary>
/// Nobody sees another company's shirts, and only a site admin sees the admin pages. The addresses are read from the API itself,
/// so one added later is tested too.
/// </summary>
public sealed class IsolationTests(TwoCompanies two) : IClassFixture<TwoCompanies>
{
    /// <summary>What anyone may open without signing in: signing in itself, and the public page an issued report's QR code opens.</summary>
    private static readonly string[] Open = ["api/auth/", "api/verify/"];

    private List<(string Method, string Template)> Routes(Func<string, bool> which) =>
        [.. two.Site.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items.OfType<ControllerActionDescriptor>()
            .SelectMany(a => a.ActionConstraints!.OfType<Microsoft.AspNetCore.Mvc.ActionConstraints.HttpMethodActionConstraint>()
                .SelectMany(c => c.HttpMethods).Select(m => (m, a.AttributeRouteInfo!.Template!)))
            .Where(r => which(r.Item2))];

    /// <summary>A real address for a route: <paramref name="slug"/>'s, about <paramref name="of"/>'s things.</summary>
    private static string Address(string template, string slug, Holdings of)
    {
        var id = template switch
        {
            _ when template.Contains("/ai-logs") => of.AiLog.ToString(),
            _ when template.Contains("/comparisons") => $"{of.Comparison}",
            _ when template.Contains("/features/") => $"{of.Feature}",
            _ when template.Contains("/files/{id") => $"{of.ShirtFile}",
            _ when template.Contains("/libraries") => $"{of.Library}",
            _ when template.Contains("/runs") => $"{of.Run}",
            _ when template.Contains("/shirt-images") => $"{of.ShirtImage}",
            _ when template.Contains("/source-images") => $"{of.SourceImage}",
            _ => $"{of.Shirt}",
        };
        var path = template.Replace("{company}", slug).Replace("{shirtId:int}", $"{of.Shirt}").Replace("{featureId:int}", $"{of.Feature}")
            .Replace("{fileId:int}", $"{of.Document}").Replace("{version:int}", "1").Replace("{n:int}", "0").Replace("{side}", "hero")
            .Replace("{userId}", of.Member).Replace("{reference}", of.Reference);
        path = Regex.Replace(path, @"\{id(:\w+)?\}", id);
        Assert.DoesNotContain("{", path);
        if (template.EndsWith("/crop")) path += $"?kind=source&id={of.SourceImage}&box=0,0,1000,1000";
        if (template.EndsWith("/ai-logs")) path += $"?shirtId={of.Shirt}";
        return "/" + path;
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient who, string method, string address) =>
        who.SendAsync(new HttpRequestMessage(new HttpMethod(method), address) { Content = method is "GET" or "DELETE" ? null : BodyFor(address) });

    /// <summary>A body good enough to be read, so a refusal is about who is asking and not what was sent.</summary>
    private static HttpContent BodyFor(string address) =>
        address.EndsWith("/images") || address.EndsWith("/upload") || address.EndsWith("/files") || address.EndsWith("/documents")
            || address.EndsWith("/report-photos") || address.EndsWith("/logo") || address.EndsWith("/signatures")
            ? Json.Form([("a.jpg", TestPhoto.Jpeg(60, 60))], ("view", "Front"))
            : Json.Body(address.EndsWith("/builder") ? new { } : new
            {
                title = "Hacked", notes = "x", name = "Hacked", description = "Hacked", observation = "x", region = "x", category = "Other", permanence = "Permanent",
                review = "Confirmed", rejected = true, side = "match", box = new[] { 1, 1, 10, 10 }, answers = new { }, view = "Front", quarterTurns = 1, w = 1, h = 1,
                firstName = "a", surname = "b", email = "a@b.c", phone = "1", address = "x", activity = "StepOpened", step = "Details", reviewConfirmed = true,
                kind = "KitType", value = "x", location = "x", photosAsLinks = true, password = "hacked-pass-1", newPassword = "hacked-pass-1", locked = true, isAdmin = true, role = "User", apiKey = "x",
            });

    [Fact]
    public async Task Nothing_but_signing_in_and_an_issued_report_opens_without_an_account()
    {
        var routes = Routes(t => !Open.Any(t.StartsWith));
        Assert.True(routes.Count > 100, $"Only {routes.Count} routes were found.");
        foreach (var (method, template) in routes)
            Assert.True((await SendAsync(two.Nobody, method, Address(template, "iconic", two.Iconic))).StatusCode == HttpStatusCode.Unauthorized, $"{method} {template}");
    }

    [Theory]
    [InlineData("ann")]    // a company's ordinary user
    [InlineData("boss")]   // a company's own admin isn't an admin of the site
    public async Task Admin_pages_are_only_for_site_admins(string who)
    {
        var routes = Routes(t => t.StartsWith("api/admin/"));
        Assert.True(routes.Count > 30, $"Only {routes.Count} routes were found.");
        foreach (var (method, template) in routes)
            Assert.True((await SendAsync(who == "ann" ? two.Ann : two.Boss, method, Address(template, "", two.Iconic))).StatusCode == HttpStatusCode.Forbidden, $"{method} {template}");
        using var db = two.Site.Data.Open();
        Assert.Equal(4, await db.Users.CountAsync());
    }

    /// <summary>Asking at the other company's address: it may as well not exist.</summary>
    [Fact]
    public async Task Another_companys_address_is_not_found()
    {
        var before = await FingerprintAsync();
        foreach (var (method, template) in Routes(t => t.StartsWith("api/c/")))
            foreach (var who in new[] { two.Ann, two.Boss })
                Assert.True((await SendAsync(who, method, Address(template, "other", two.Other))).StatusCode == HttpStatusCode.NotFound, $"{method} {template}");
        Assert.Equal(before, await FingerprintAsync());
    }

    /// <summary>Asking at your own company's address, with the id of something of the other's.</summary>
    [Fact]
    public async Task Another_companys_ids_are_not_found_at_your_own_address()
    {
        var before = await FingerprintAsync();
        var routes = Routes(t => t.StartsWith("api/c/") && (t[(t.IndexOf('}') + 1)..].Contains('{') || t.EndsWith("/crop") || t.EndsWith("/ai-logs")));
        Assert.True(routes.Count > 50, $"Only {routes.Count} routes were found.");
        foreach (var (method, template) in routes)
        {
            var response = await SendAsync(two.Boss, method, Address(template, "iconic", two.Other));
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{method} {template}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        }
        Assert.Equal(before, await FingerprintAsync());
    }

    /// <summary>Lists have no id to refuse, so nothing of the other company's may be in them.</summary>
    [Fact]
    public async Task Lists_hold_only_your_own_companys_things()
    {
        foreach (var (method, template) in Routes(t => !t.StartsWith("api/admin/") && !Open.Any(t.StartsWith)).Where(r => r.Method == "GET"))
            foreach (var who in new[] { two.Ann, two.Boss })
            {
                if (template.Contains("logo") || template.Contains("signature")) continue;   // pictures, and Iconic's people have no signature
                var text = await (await SendAsync(who, method, Address(template, "iconic", two.Iconic))).Content.ReadAsStringAsync();
                Assert.False(text.Contains("Other secret") || text.Contains("Other ") || text.Contains("/other/"), $"{template}: {text}");
            }
        Assert.Contains("Iconic secret shirt", await two.Ann.GetStringAsync("/api/c/iconic/shirts"));
    }

    [Fact]
    public async Task A_run_cannot_mix_two_companies()
    {
        foreach (var (shirt, library) in new[] { (two.Iconic.Shirt, two.Other.Library), (two.Other.Shirt, two.Iconic.Library), (two.Other.Shirt, two.Other.Library) })
            Assert.Equal(HttpStatusCode.BadRequest, (await two.Ann.PostAsync("/api/c/iconic/runs", Json.Body(new { shirtId = shirt, libraryId = library }))).StatusCode);
    }

    [Fact]
    public async Task Ids_inside_a_request_cannot_reach_another_company()
    {
        var link = await two.Ann.PutAsync($"/api/c/iconic/shirts/{two.Iconic.Shirt}/report/options",
            Json.Body(new { photosAsLinks = true, links = new[] { new { sourceImageId = two.Other.SourceImage, url = "https://evil.test" } } }));
        Assert.Equal(HttpStatusCode.NotFound, link.StatusCode);
        var photo = await two.Ann.PutAsync($"/api/c/iconic/shirts/{two.Iconic.Shirt}/grading",
            Json.Body(new { answers = new { manualEvidence = new[] { new { fileId = two.Other.ShirtFile, text = "x" } } } }));
        Assert.Equal(HttpStatusCode.BadRequest, photo.StatusCode);
        var run = await two.Ann.PutAsync($"/api/c/iconic/shirts/{two.Iconic.Shirt}/grading", Json.Body(new { answers = new { }, runId = two.Other.Run }));
        Assert.Equal(HttpStatusCode.BadRequest, run.StatusCode);
    }

    [Fact]
    public async Task Another_persons_signature_is_not_found()
    {
        Assert.Equal(HttpStatusCode.OK, (await two.Bob.GetAsync($"/api/profile/signatures/{two.Other.Signature}/file")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await two.Ann.GetAsync($"/api/profile/signatures/{two.Other.Signature}/file")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await two.Ann.DeleteAsync($"/api/profile/signatures/{two.Other.Signature}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await two.Ann.PutAsync($"/api/profile/signatures/{two.Other.Signature}", Json.Body(new { label = "x" }))).StatusCode);
    }

    /// <summary>Company settings are for the company's admin; the server's folders are for site admins.</summary>
    [Fact]
    public async Task An_ordinary_user_cannot_run_the_company()
    {
        foreach (var (method, template) in Routes(t => t.StartsWith("api/c/{company}/settings")).Where(r => r.Method != "GET"))
            Assert.True((await SendAsync(two.Ann, method, Address(template, "iconic", two.Iconic with { Member = two.Other.Member }))).StatusCode == HttpStatusCode.Forbidden, $"{method} {template}");
        Assert.Equal(HttpStatusCode.Forbidden, (await two.Ann.GetAsync($"/api/c/iconic/ai-logs?shirtId={two.Iconic.Shirt}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await two.Boss.PostAsync("/api/companies", Json.Body(new { name = "Mine" }))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await two.Boss.DeleteAsync("/api/c/iconic/settings")).StatusCode);
        Assert.DoesNotContain(@"D:\\secret", await two.Boss.GetStringAsync("/api/c/iconic/libraries"));
        Assert.Contains(@"D:\\secret", await two.Root.GetStringAsync("/api/c/iconic/libraries"));
    }

    [Fact]
    public async Task A_site_admin_can_open_every_company()
    {
        foreach (var of in new[] { two.Iconic, two.Other })
            Assert.Equal($"{of.Name} secret shirt", (await two.Root.GetJsonAsync($"/api/c/{of.Slug}/shirts/{of.Shirt}")).GetProperty("title").GetString());
    }

    /// <summary>Everything the other company has, so a change to any of it shows.</summary>
    private async Task<string> FingerprintAsync()
    {
        using var db = two.Site.Data.Open();
        var c = two.Other.Company;
        return System.Text.Json.JsonSerializer.Serialize(new
        {
            Shirt = await db.Shirts.AsNoTracking().Where(s => s.CompanyId == c).ToListAsync(),
            Features = await db.ShirtFeatures.AsNoTracking().Where(f => f.Shirt!.CompanyId == c).ToListAsync(),
            Images = await db.ShirtImages.AsNoTracking().Where(f => f.Shirt!.CompanyId == c).ToListAsync(),
            Sources = await db.SourceImages.AsNoTracking().Where(f => f.Library!.CompanyId == c).ToListAsync(),
            Runs = await db.Runs.AsNoTracking().Where(f => f.CompanyId == c).ToListAsync(),
            Comparisons = await db.Comparisons.AsNoTracking().Include(x => x.Findings).Where(x => x.Sighting!.Run!.CompanyId == c).ToListAsync(),
            Files = await db.StoredFiles.AsNoTracking().Where(f => f.CompanyId == c).ToListAsync(),
            Company = await db.Companies.AsNoTracking().Where(x => x.Id == c).ToListAsync(),
            Members = await db.CompanyMembers.AsNoTracking().Where(x => x.CompanyId == c).Select(m => new { m.UserId, m.Role }).ToListAsync(),
        });
    }
}
