using System.IO.Compression;
using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Veriworn.API.Security;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Tests.Support;

namespace Veriworn.Tests.Api;

/// <summary>The usual ways of attacking a website, tried against the real one.</summary>
public sealed class SiteProtectionTests(TwoCompanies two) : IClassFixture<TwoCompanies>
{
    private string Shirt => $"/api/c/iconic/shirts/{two.Iconic.Shirt}";

    private static async Task<HttpStatusCode> StatusAsync(Task<HttpResponseMessage> response) => (await response).StatusCode;

    // ---- Requests forged by another website ----

    [Theory]
    [InlineData("Sec-Fetch-Site", "cross-site", true)]
    [InlineData("Sec-Fetch-Site", "same-site", true)]
    [InlineData("Sec-Fetch-Site", "same-origin", false)]
    [InlineData("Sec-Fetch-Site", "none", false)]
    [InlineData("Origin", "https://evil.test", true)]
    [InlineData("Origin", "null", true)]
    [InlineData("Origin", "http://localhost", false)]
    [InlineData("X-Nothing", "x", false)]   // not a browser
    public async Task Another_website_cannot_act_as_someone_signed_in(string header, string value, bool refused)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/page-views") { Content = Json.Body(new { path = "/iconic" }) };
        request.Headers.TryAddWithoutValidation(header, value);
        Assert.Equal(refused ? HttpStatusCode.Forbidden : HttpStatusCode.NoContent, (await two.Ann.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Following_a_link_from_another_website_still_works()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Sec-Fetch-Site", "cross-site");
        Assert.Equal(HttpStatusCode.OK, (await two.Nobody.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Other_websites_are_not_given_answers()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Add("Origin", "https://evil.test");
        Assert.False((await two.Ann.SendAsync(request)).Headers.Contains("Access-Control-Allow-Origin"));
    }

    // ---- Headers ----

    [Theory]
    [InlineData("/")]
    [InlineData("/api/auth/setup")]
    [InlineData("/api/nothing-here")]
    [InlineData("/api/c/iconic/shirts")]   // refused, and protected all the same
    public async Task Every_answer_carries_the_protections(string url)
    {
        var h = (await two.Nobody.GetAsync(url)).Headers;
        Assert.Equal(SecurityHeaders.ContentPolicy, h.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", h.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", h.GetValues("X-Frame-Options").Single());
        Assert.False(h.Contains("Server"));
        Assert.DoesNotContain("'unsafe-inline'", SecurityHeaders.ContentPolicy.Split(';').Single(p => p.Contains("script-src")));
    }

    [Fact]
    public async Task A_companys_data_is_not_kept_after_signing_out()
    {
        Assert.True((await two.Ann.GetAsync("/api/c/iconic/shirts")).Headers.CacheControl!.NoStore);
        var photo = (await two.Ann.GetAsync($"/api/c/iconic/files/{two.Iconic.ShirtFile}")).Headers;
        Assert.True(photo.CacheControl!.Private && photo.CacheControl.NoCache);
        Assert.Equal("same-origin", photo.GetValues("Cross-Origin-Resource-Policy").Single());
        Assert.Equal("cross-origin", (await two.Nobody.GetAsync($"/api/verify/{two.Iconic.Reference}")).Headers.GetValues("Cross-Origin-Resource-Policy").Single());
    }

    [Fact]
    public async Task An_unknown_api_address_is_not_the_web_apps_page()
    {
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(two.Ann.GetAsync("/api/no/such/thing")));
        Assert.Contains("Veriworn", await two.Nobody.GetStringAsync("/iconic/shirts"));
        Assert.True((await two.Nobody.GetAsync("/index.html")).Headers.CacheControl!.NoCache);
        Assert.Contains("immutable", (await two.Nobody.GetAsync("/assets/app-1.js")).Headers.CacheControl!.ToString());
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(two.Nobody.GetAsync("/favicon.svg")));
    }

    // ---- Cookies and accounts ----

    [Fact]
    public async Task The_sign_in_cookie_cannot_be_read_by_scripts_or_made_up()
    {
        var response = await two.Site.Browser().PostAsync("/api/auth/login", Json.Body(new { email = "ann@test.local", password = TestSite.Password }));
        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("wp_auth="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        var value = cookie.Split(';')[0];
        foreach (var (tampered, expected) in new[] { (value, HttpStatusCode.OK), (value[..^6] + "AAAAAA", HttpStatusCode.Unauthorized), ("wp_auth=admin", HttpStatusCode.Unauthorized) })
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
            request.Headers.Add("Cookie", tampered);
            Assert.Equal(expected, (await two.Site.Browser().SendAsync(request)).StatusCode);
        }
    }

    [Fact]
    public async Task Nobody_can_make_themselves_an_account_or_an_admin()
    {
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(two.Nobody.PostAsync("/api/auth/register", Json.Body(new { email = "evil@test.local", password = "longenough1", isAdmin = true }))));
        // Fields that aren't the form's are ignored.
        await two.Ann.PutJsonAsync("/api/profile", new { displayName = "ann", useDefaultSignature = true, isAdmin = true, id = two.Other.Member, companyId = two.Other.Company });
        Assert.False((await two.Ann.GetJsonAsync("/api/auth/me")).GetProperty("isAdmin").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(two.Ann.GetAsync("/api/c/other/shirts")));
        var id = (await two.Ann.PostJsonAsync("/api/c/iconic/shirts", new { title = "Mine", notes = "a mark", companyId = two.Other.Company, ownerId = two.Other.Member })).GetProperty("id").GetInt32();
        using var db = two.Site.Data.Open();
        Assert.Equal(two.Iconic.Company, (await db.Shirts.SingleAsync(s => s.Id == id)).CompanyId);
    }

    [Fact]
    public async Task Changes_to_an_account_take_effect_at_once()
    {
        var user = await two.Site.AddUserAsync("eve@test.local", companies: (two.Iconic.Company, CompanyRole.User));
        var eve = await two.Site.SignInAsync("eve@test.local");
        await two.Root.PutJsonAsync($"/api/admin/users/{user.Id}", new { isAdmin = true });
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(eve.GetAsync("/api/admin/users")));
        await two.Root.PutJsonAsync($"/api/admin/users/{user.Id}", new { isAdmin = false });
        Assert.Equal(HttpStatusCode.Forbidden, await StatusAsync(eve.GetAsync("/api/admin/users")));
        await two.Root.PostJsonAsync($"/api/admin/users/{user.Id}/password", new { newPassword = "another-pass-2" });
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(eve.GetAsync("/api/c/iconic/shirts")));
        eve = await two.Site.SignInAsync("eve@test.local", "another-pass-2");
        await two.Root.PostJsonAsync($"/api/admin/users/{user.Id}/lock", new { locked = true });
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(eve.GetAsync("/api/c/iconic/shirts")));
        await two.Root.PostJsonAsync($"/api/admin/users/{user.Id}/lock", new { locked = false });
        eve = await two.Site.SignInAsync("eve@test.local", "another-pass-2");
        using (var db = two.Site.Data.Open()) await db.CompanyMembers.Where(m => m.UserId == user.Id).ExecuteDeleteAsync();
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(eve.GetAsync("/api/c/iconic/shirts")));
        Assert.Equal(HttpStatusCode.NoContent, await StatusAsync(two.Root.DeleteAsync($"/api/admin/users/{user.Id}")));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(eve.GetAsync("/api/companies")));
    }

    [Fact]
    public async Task Guessing_a_password_locks_the_account_and_never_says_whether_it_exists()
    {
        await two.Site.AddUserAsync("victim@test.local", companies: (two.Iconic.Company, CompanyRole.User));
        for (var i = 0; i < 5; i++) Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(two.Nobody.PostAsync("/api/auth/login", Json.Body(new { email = "victim@test.local", password = $"guess-{i}" }))));
        var locked = await two.Nobody.PostAsync("/api/auth/login", Json.Body(new { email = "victim@test.local", password = TestSite.Password }));
        var unknown = await two.Nobody.PostAsync("/api/auth/login", Json.Body(new { email = "nobody@test.local", password = "x" }));
        var empty = await two.Nobody.PostAsync("/api/auth/login", Json.Body(new { }));
        Assert.Equal((HttpStatusCode.Unauthorized, ""), (locked.StatusCode, await locked.Content.ReadAsStringAsync()));
        Assert.Equal((HttpStatusCode.Unauthorized, ""), (unknown.StatusCode, await unknown.Content.ReadAsStringAsync()));
        Assert.Equal(HttpStatusCode.Unauthorized, empty.StatusCode);
    }

    // ---- Too many requests ----

    [Fact]
    public async Task Signing_in_and_looking_up_reports_are_limited()
    {
        await using var site = new TestSite { Settings = new() { ["RateLimits:SignInPerMinute"] = "3", ["RateLimits:VerifyPerMinute"] = "2", ["RateLimits:AllPerMinute"] = "8" } };
        var http = site.Browser();
        Task<HttpResponseMessage> SignIn() => http.PostAsync("/api/auth/login", Json.Body(new { email = "a@b.c", password = "x" }));
        for (var i = 0; i < 3; i++) Assert.Equal(HttpStatusCode.Unauthorized, (await SignIn()).StatusCode);
        var refused = await SignIn();
        Assert.Equal((HttpStatusCode.TooManyRequests, $"\"{RateLimits.TooMany}\""), (refused.StatusCode, await refused.Content.ReadAsStringAsync()));
        Assert.Equal(60, refused.Headers.RetryAfter!.Delta!.Value.TotalSeconds);
        for (var i = 0; i < 2; i++) Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(http.GetAsync("/api/verify/TM-000001")));
        Assert.Equal(HttpStatusCode.TooManyRequests, await StatusAsync(http.GetAsync("/api/verify/TM-000001")));
        for (var i = 0; i < 3; i++) await http.GetAsync("/api/auth/setup");
        Assert.Equal(HttpStatusCode.TooManyRequests, await StatusAsync(http.GetAsync("/api/auth/setup")));
    }

    // ---- Uploads ----

    [Theory]
    [InlineData("page.jpg", "<script>alert(1)</script>")]
    [InlineData("page.html", "<script>alert(1)</script>")]
    [InlineData("shell.aspx", "<%@ Page %>")]
    [InlineData("logo.svg", "<svg onload='alert(1)'/>")]
    public async Task Only_real_photos_are_accepted(string name, string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(two.Ann.PostAsync($"{Shirt}/images", Json.Form([("ok.jpg", TestPhoto.Jpeg()), (name, bytes)], ("view", "Front")))));
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(two.Ann.PostAsync($"{Shirt}/documents/report-photos", Json.Form([(name, bytes)]))));
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(two.Boss.PutAsync("/api/c/iconic/settings/logo", Json.Form([(name, bytes)]))));
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(two.Ann.PostAsync("/api/profile/signatures", Json.Form([(name, bytes)]))));
        Assert.Equal(0, (await two.Ann.PostAsync($"/api/c/iconic/libraries/{two.Iconic.Library}/files", Json.Form([(name, bytes)])).Result.ReadAsync()).GetProperty("saved").GetInt32());
        Assert.Single((await two.Ann.GetJsonAsync(Shirt)).GetProperty("images").EnumerateArray());   // nor the good one sent with it
    }

    /// <summary>A picture a few kilobytes long that would fill the server's memory when opened.</summary>
    [Fact]
    public async Task A_picture_that_unpacks_to_an_enormous_one_is_refused() =>
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(two.Ann.PostAsync($"{Shirt}/images", Json.Form([("bomb.png", Bomb(60000, 60000))], ("view", "Front")))));

    /// <summary>A valid PNG header claiming a huge size.</summary>
    internal static byte[] Bomb(int width, int height)
    {
        static byte[] Big(int n) => [(byte)(n >> 24), (byte)(n >> 16), (byte)(n >> 8), (byte)n];
        static byte[] Chunk(string type, byte[] data)
        {
            byte[] body = [.. Encoding.ASCII.GetBytes(type), .. data];
            var crc = uint.MaxValue;
            foreach (var b in body)
            {
                crc ^= b;
                for (var i = 0; i < 8; i++) crc = (crc & 1) != 0 ? 0xEDB88320 ^ (crc >> 1) : crc >> 1;
            }
            return [.. Big(data.Length), .. body, .. Big((int)~crc)];
        }
        using var packed = new MemoryStream();
        using (var zip = new ZLibStream(packed, CompressionLevel.Fastest, true)) zip.Write(new byte[1000]);
        return [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, .. Chunk("IHDR", [.. Big(width), .. Big(height), 8, 0, 0, 0, 0]), .. Chunk("IDAT", packed.ToArray()), .. Chunk("IEND", [])];
    }

    [Theory]
    [InlineData(@"..\..\..\web.config.jpg")]
    [InlineData("../../../etc/passwd.jpg")]
    [InlineData("/etc/x.jpg")]
    [InlineData(@"C:\Windows\x.jpg")]
    public async Task A_photos_name_cannot_climb_out_of_its_library(string path)
    {
        await (await two.Ann.PostAsync($"/api/c/iconic/libraries/{two.Iconic.Library}/files", Json.Form([("x.jpg", TestPhoto.Jpeg())], ("paths", path)))).ReadAsync();
        using var db = two.Site.Data.Open();
        Assert.All(await db.SourceImages.Select(i => i.ExternalKey).ToListAsync(), key =>
            Assert.False(key.Contains("..") || key.StartsWith('/') || key.Contains(':') || key.Contains('\\'), key));
    }

    [Theory]
    [InlineData("/../appsettings.json")]
    [InlineData("/%2e%2e/appsettings.json")]
    [InlineData("/..%5cappsettings.json")]
    [InlineData("/appsettings.Local.json")]
    [InlineData("/web.config")]
    public async Task The_servers_own_files_are_never_served(string path) =>
        Assert.DoesNotContain("ConnectionStrings", await (await two.Nobody.GetAsync(path)).Content.ReadAsStringAsync());

    // ---- Text that tries to be something else ----

    [Theory]
    [InlineData("' OR 1=1 --")]
    [InlineData("'; DROP TABLE Shirts; --")]
    [InlineData("%")]
    public async Task Text_is_never_run_as_sql(string text)
    {
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(two.Ann.GetAsync($"/api/c/{Uri.EscapeDataString(text)}/shirts")));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(two.Nobody.GetAsync($"/api/verify/{Uri.EscapeDataString(text)}")));
        Assert.Equal(0, (await two.Root.GetJsonAsync($"/api/admin/data/players?search={Uri.EscapeDataString("zz" + text)}&sortBy={Uri.EscapeDataString(text)}")).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(two.Nobody.PostAsync("/api/auth/login", Json.Body(new { email = text, password = text }))));
    }

    [Fact]
    public async Task Scripts_in_text_come_back_as_text()
    {
        const string script = "<script>alert(1)</script>";
        var id = (await two.Ann.PostJsonAsync("/api/c/iconic/shirts", new { title = script, notes = script })).GetProperty("id").GetInt32();
        var response = await two.Ann.GetAsync($"/api/c/iconic/shirts/{id}");
        Assert.Equal("application/json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());   // so a browser never opens it as a page
        Assert.Equal(script, (await response.ReadAsync()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task A_link_must_be_a_web_address()
    {
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(two.Ann.PutAsync($"{Shirt}/report/options",
            Json.Body(new { photosAsLinks = true, links = new[] { new { sourceImageId = two.Iconic.SourceImage, url = "javascript:alert(1)" } } }))));
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(two.Boss.PutAsync("/api/c/iconic/settings", Json.Body(new { name = "Iconic", primaryColor = "red;background:url(//evil)" }))));
    }

    /// <summary>What goes wrong inside stays inside, on the live site.</summary>
    [Fact]
    public async Task The_live_site_uses_https_and_never_shows_its_errors()
    {
        await using var site = new TestSite { Environment = "Production", Settings = new() { ["https_port"] = "443" } };
        var http = site.Browser();
        var response = await http.GetAsync("/api/auth/setup");
        Assert.Equal((HttpStatusCode.TemporaryRedirect, "https://localhost/api/auth/setup"), (response.StatusCode, response.Headers.Location!.ToString()));
        var broken = await http.PostAsync("https://localhost/api/auth/login", new StringContent("{ nonsense", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, broken.StatusCode);
        Assert.DoesNotContain(" at Veriworn", await broken.Content.ReadAsStringAsync());
        Assert.Equal("nosniff", broken.Headers.GetValues("X-Content-Type-Options").Single());
    }
}
