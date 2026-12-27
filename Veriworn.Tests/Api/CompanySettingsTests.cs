using System.Net;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Tests.Support;

namespace Veriworn.Tests.Api;

/// <summary>Company settings: details, templates, colours, logo, the Claude key and the people.</summary>
public sealed class CompanySettingsTests(TwoCompanies two) : IClassFixture<TwoCompanies>
{
    private const string Url = "/api/c/iconic/settings";

    [Fact]
    public async Task Details_templates_and_style()
    {
        Task<(int, string)> No(string path, object body) => two.Boss.PutAsync(Url + path, body).RefusedAsync();
        Assert.Equal("The company needs a name.", (await No("", new { name = " " })).Item2);
        Assert.StartsWith("Colours must be hex", (await No("", new { name = "Iconic", secondaryColor = "red" })).Item2);
        Assert.Equal(400, (await No("", new { name = "Iconic", slug = "a b" })).Item1);
        Assert.StartsWith("Another company already uses", (await No("", new { name = "Iconic", slug = "other" })).Item2);
        var saved = await two.Boss.PutJsonAsync(Url, new { name = "Iconic Two", tagline = "t", primaryColor = "#112233", secondaryColor = "#11223344", website = "iconic.test", slug = "Iconic" });
        Assert.Equal("Iconic Two", saved.Str("name"));
        Assert.Equal("The template is too large to save.", (await No("/templates", new { report = new { x = new string('x', 200_001) } })).Item2);
        await two.Boss.PutJsonAsync($"{Url}/templates", new { report = new { shortName = "ICO" }, certificate = new { a = 1 } });
        Assert.Equal("The style is too large to save.", (await No("/app-style", new { appStyle = new { x = new string('x', 4001) } })).Item2);
        await two.Boss.PutJsonAsync($"{Url}/app-style", new { appStyle = new { font = "Inter" } });
        var now = await two.Ann.GetStringAsync(Url);
        Assert.Contains("ICO", now);
        Assert.Contains("Inter", now);
        await two.Boss.PutJsonAsync($"{Url}/app-style", new { appStyle = (object?)null });
        await two.Boss.PutJsonAsync($"{Url}/templates", new { report = "not an object" });
        Assert.DoesNotContain("ICO", await two.Ann.GetStringAsync(Url));
    }

    /// <summary>A web address name can be changed; the old one stops working.</summary>
    [Fact]
    public async Task The_address_name_moves()
    {
        await two.Bob.PutJsonAsync("/api/c/other/settings", new { name = "Other", slug = "moved" });
        Assert.Equal(HttpStatusCode.NotFound, (await two.Bob.GetAsync("/api/c/other/settings")).StatusCode);
        await two.Bob.PutJsonAsync("/api/c/moved/settings", new { name = "Other", slug = "other" });
    }

    [Fact]
    public async Task The_claude_key_is_never_shown()
    {
        const string key = "sk-ant-test-0000000000000000WXYZ";
        Assert.StartsWith("That doesn't look like", (await two.Boss.PutAsync($"{Url}/claude-key", new { apiKey = "nope" }).RefusedAsync()).Message);
        Assert.Equal(400, (await two.Boss.PutAsync($"{Url}/claude-key", new { }).RefusedAsync()).Status);
        Assert.False((await two.Ann.GetJsonAsync("/api/c/iconic/status")).GetProperty("apiKeyConfigured").GetBoolean());
        var saved = await two.Boss.PutAsync($"{Url}/claude-key", new { apiKey = key });
        Assert.DoesNotContain(key, await saved.Content.ReadAsStringAsync());
        Assert.True((await two.Ann.GetJsonAsync("/api/c/iconic/status")).GetProperty("apiKeyConfigured").GetBoolean());
        foreach (var url in new[] { Url, "/api/companies", "/api/auth/me", "/api/c/iconic/status" }) Assert.DoesNotContain(key[..20], await two.Boss.GetStringAsync(url));
        using (var db = two.Site.Data.Open())
        {
            Assert.DoesNotContain("0000000", (await db.Companies.SingleAsync(c => c.Slug == "iconic")).ClaudeApiKeyProtected);
            Assert.DoesNotContain(await db.AuditEvents.Select(e => e.DeveloperInformation).ToListAsync(), d => d!.Contains(key));
        }
        await (await two.Boss.DeleteAsync($"{Url}/claude-key")).ReadAsync();
        Assert.False((await two.Ann.GetJsonAsync("/api/c/iconic/status")).GetProperty("apiKeyConfigured").GetBoolean());
    }

    [Fact]
    public async Task The_logo()
    {
        Assert.Equal("Choose an image file to upload.", (await two.Boss.PutAsync($"{Url}/logo", Json.Form([], ("x", "1"))).RefusedAsync()).Message);
        Assert.StartsWith("That image is too large.", (await two.Boss.PutAsync($"{Url}/logo", Json.Form([("a.png", new byte[5 * 1024 * 1024 + 1])])).RefusedAsync()).Message);
        await (await two.Boss.PutAsync($"{Url}/logo", Json.Form([("a.png", TestPhoto.Png(2000, 900))]))).ReadAsync();
        var logo = await two.Ann.GetAsync($"{Url}/logo");
        Assert.Equal("image/png", logo.Content.Headers.ContentType!.MediaType);
        await (await two.Boss.DeleteAsync($"{Url}/logo")).ReadAsync();
        Assert.Equal(404, (await two.Ann.GetAsync($"{Url}/logo").RefusedAsync()).Status);
    }

    [Fact]
    public async Task Members()
    {
        var url = $"{Url}/members";
        var boss = (await two.Boss.GetJsonAsync("/api/auth/me")).Str("id");
        var user = await two.Site.AddUserAsync("member@test.local");
        Assert.Equal(400, (await two.Boss.PostAsync(url, new { email = "x@test.local", role = 9 }).RefusedAsync()).Status);
        Assert.StartsWith("There's no account", (await two.Boss.PostAsync(url, new { }).RefusedAsync()).Message);
        await two.Boss.PostJsonAsync(url, new { email = " member@test.local " });
        Assert.StartsWith("They're already a member", (await two.Boss.PostAsync(url, new { email = "member@test.local" }).RefusedAsync()).Message);
        Assert.Equal(404, (await two.Boss.PutAsync($"{url}/none", new { role = "User" }).RefusedAsync()).Status);
        Assert.Equal(400, (await two.Boss.PutAsync($"{url}/{user.Id}", new { role = 9 }).RefusedAsync()).Status);
        Assert.StartsWith("A company needs at least one", (await two.Boss.PutAsync($"{url}/{boss}", new { role = "User" }).RefusedAsync()).Message);
        Assert.StartsWith("A company needs at least one", (await two.Boss.DeleteAsync($"{url}/{boss}").RefusedAsync()).Message);
        await two.Boss.PutJsonAsync($"{url}/{user.Id}", new { role = "CompanyAdmin" });
        Assert.StartsWith("That's their only company", (await two.Boss.DeleteAsync($"{url}/{user.Id}").RefusedAsync()).Message);
        Assert.StartsWith("You can't leave your only", (await two.Boss.DeleteAsync($"{url}/{boss}").RefusedAsync()).Message);
        Assert.Equal(404, (await two.Boss.DeleteAsync($"{url}/none").RefusedAsync()).Status);
        Assert.Equal(3, (await two.Ann.GetJsonAsync(url)).GetArrayLength());
        await two.Bob.PostJsonAsync("/api/c/other/settings/members", new { email = "member@test.local" });
        Assert.Equal(2, (await (await two.Boss.DeleteAsync($"{url}/{user.Id}")).ReadAsync()).GetArrayLength());
        await (await two.Bob.DeleteAsync($"/api/c/other/settings/members/{user.Id}")).Content.ReadAsStringAsync();
    }

    [Fact]
    public async Task Making_and_deleting_a_company()
    {
        Assert.Equal("Give the company a name.", (await two.Root.PostAsync("/api/companies", new { name = "" }).RefusedAsync()).Message);
        var slug = (await two.Root.PostJsonAsync("/api/companies", new { name = "Short Lived" })).Str("slug");
        var lone = await two.Site.AddUserAsync("lone@test.local");
        await two.Root.PostJsonAsync($"/api/c/{slug}/settings/members", new { email = "lone@test.local" });
        Assert.Contains("have no other company", (await two.Root.DeleteAsync($"/api/c/{slug}/settings").RefusedAsync()).Message);
        using (var db = two.Site.Data.Open()) await db.CompanyMembers.Where(m => m.UserId == lone.Id).ExecuteDeleteAsync();
        Assert.Contains("1 member has no other company", (await two.Root.DeleteAsync($"/api/c/{slug}/settings").RefusedAsync()).Message);
        using (var db = two.Site.Data.Open()) await db.CompanyMembers.Where(m => m.Company!.Slug == slug).ExecuteDeleteAsync();
        await (await two.Root.DeleteAsync($"/api/c/{slug}/settings")).ReadAsync();
        Assert.StartsWith("Only an empty company", (await two.Root.DeleteAsync("/api/c/iconic/settings").RefusedAsync()).Message);
        Assert.Equal("Iconic", (await two.Ann.GetJsonAsync("/api/companies"))[0].Str("name")![..6]);
    }
}
