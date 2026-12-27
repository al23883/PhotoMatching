using System.Net;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Tests.Support;

namespace Veriworn.Tests.Api;

/// <summary>The site admin's pages for users, companies and dropdown values.</summary>
public sealed class AdminPagesTests(TwoCompanies two) : IClassFixture<TwoCompanies>
{
    private const string Users = "/api/admin/users", Lookups = "/api/admin/lookups";

    [Fact]
    public async Task Creating_users()
    {
        Task<(int, string)> No(object body) => two.Root.PostAsync(Users, body).RefusedAsync();
        Assert.Equal((400, "Email and password are required."), await No(new { email = " ", password = "x" }));
        Assert.Equal((400, "That company doesn't exist."), await No(new { email = "n@test.local", password = TestSite.Password, companyId = 999 }));
        Assert.Equal((400, "Choose a role from the list."), await No(new { email = "n@test.local", password = TestSite.Password, companyRole = 7 }));
        Assert.Equal((400, "A user with that email already exists."), await No(new { email = "ann@test.local", password = TestSite.Password }));
        Assert.Equal(400, (await No(new { email = "n@test.local", password = "short" })).Item1);
        var joined = await two.Root.PostJsonAsync(Users, new { email = "joined@test.local", password = TestSite.Password, companyId = two.Iconic.Company, isAdmin = true });
        var own = await two.Root.PostJsonAsync(Users, new { email = "own@test.local", password = TestSite.Password, newCompanyName = "Own Ltd" });
        await two.Root.PostJsonAsync(Users, new { email = "plain@test.local", password = TestSite.Password });
        var list = (await two.Root.GetJsonAsync(Users)).EnumerateArray().ToDictionary(u => u.Str("email")!);
        Assert.True(list["joined@test.local"].GetProperty("isAdmin").GetBoolean());
        Assert.Equal("Iconic", list["joined@test.local"].GetProperty("companies")[0].Str("name"));
        Assert.Equal("Own Ltd", list["own@test.local"].GetProperty("companies")[0].Str("name"));
        Assert.Equal("plain@test.local", list["plain@test.local"].GetProperty("companies")[0].Str("name"));
        Assert.NotEqual(joined.Str("id"), own.Str("id"));
    }

    [Fact]
    public async Task Changing_and_removing_users()
    {
        var root = (await two.Root.GetJsonAsync("/api/auth/me")).Str("id")!;
        var user = await two.Site.AddUserAsync("change@test.local", companies: (two.Iconic.Company, CompanyRole.User));
        using (var db = two.Site.Data.Open())
        {
            db.Add(new Shirt { CompanyId = two.Iconic.Company, OwnerId = user.Id, Title = "Theirs" });
            db.Add(new ImageLibrary { CompanyId = two.Iconic.Company, OwnerId = user.Id, Name = "Theirs" });
            db.Add(new InvestigationRun { CompanyId = two.Iconic.Company, OwnerId = user.Id, ShirtId = two.Iconic.Shirt, LibraryId = two.Iconic.Library, Status = RunStatus.Completed, InputTokens = 5, OutputTokens = 2 });
            await db.SaveChangesAsync();
        }
        var listed = (await two.Root.GetJsonAsync(Users)).EnumerateArray().Single(u => u.Str("id") == user.Id);
        Assert.Equal((1, 1, 1, 7), (listed.Int("shirts"), listed.Int("libraries"), listed.Int("runs"), listed.Int("tokens")));

        Assert.Equal((400, "You can't lock your own account."), await two.Root.PostAsync($"{Users}/{root}/lock", new { locked = true }).RefusedAsync());
        Assert.Equal((400, "You can't delete your own account."), await two.Root.DeleteAsync($"{Users}/{root}").RefusedAsync());
        foreach (var no in new[] { two.Root.PostAsync($"{Users}/none/lock", new { locked = true }), two.Root.PutAsync($"{Users}/none", new { isAdmin = false }),
            two.Root.PostAsync($"{Users}/none/password", new { newPassword = "x" }), two.Root.DeleteAsync($"{Users}/none") })
            Assert.Equal(404, (await no.RefusedAsync()).Status);
        Assert.Equal((400, "A user with that email already exists."), await two.Root.PutAsync($"{Users}/{user.Id}", new { email = "ann@test.local" }).RefusedAsync());
        Assert.Equal(400, (await two.Root.PutAsync($"{Users}/{user.Id}", new { email = "bad name@test.local" }).RefusedAsync()).Status);
        Assert.Equal(400, (await two.Root.PostAsync($"{Users}/{user.Id}/password", new { newPassword = (string?)null }).RefusedAsync()).Status);
        await two.Root.PutJsonAsync($"{Users}/{user.Id}", new { displayName = " New Name ", email = "moved@test.local", isAdmin = false });
        await two.Site.SignInAsync("moved@test.local");
        await two.Root.PutJsonAsync($"{Users}/{root}", new { displayName = "Root", isAdmin = false });   // can't take their own rights away
        Assert.True((await two.Root.GetJsonAsync("/api/auth/me")).GetProperty("isAdmin").GetBoolean());
    }

    [Fact]
    public async Task Companies_and_the_overview()
    {
        const string url = "/api/admin/companies";
        Assert.Equal("Give the company a name.", (await two.Root.PostAsync(url, new { name = " " }).RefusedAsync()).Message);
        Assert.Equal("Choose an existing user to be the Company Admin.", (await two.Root.PostAsync(url, new { name = "New", adminEmail = "who@test.local" }).RefusedAsync()).Message);
        Assert.Equal(400, (await two.Root.PostAsync(url, new { name = "New" }).RefusedAsync()).Status);
        await two.Root.PostJsonAsync(url, new { name = new string('n', 250), adminEmail = "bob@test.local" });
        var names = (await two.Root.GetJsonAsync(url)).EnumerateArray().Select(c => c.Str("name")!).ToList();
        Assert.Contains("Iconic", names);
        Assert.Contains(new string('n', 200), names);
        var o = await two.Root.GetJsonAsync("/api/admin/overview");
        Assert.True(o.Int("users") >= 4 && o.Int("shirts") >= 2);
        Assert.True(o.GetProperty("lookupsByKind").Int("KitType") > 0);
    }

    [Fact]
    public async Task Dropdown_values()
    {
        Task<(int, string)> No(object body) => two.Root.PostAsync(Lookups, body).RefusedAsync();
        async Task<int> Add(object body) => (await two.Root.PostJsonAsync(Lookups, body)).Int("id");
        Assert.Equal("Value is required.", (await No(new { kind = "KitType", value = " " })).Item2);
        var country = await Add(new { kind = "ClubCountry", value = "Testland", isCountry = true });
        Assert.Equal("That value already exists.", (await No(new { kind = "ClubCountry", value = "Testland" })).Item2);
        Assert.StartsWith("Choose a country", (await No(new { kind = "Competition", value = "Test Cup", countryId = 99999 })).Item2);
        var cup = await Add(new { kind = "Competition", value = "Test Cup", countryId = country });
        var club = await Add(new { kind = "ClubCountry", value = "Test United", color1 = "#fff", countryId = country });
        var kit = await Add(new { kind = "KitType", value = "Test Kit", countryId = country });   // a kit has no country
        using (var db = two.Site.Data.Open())
        {
            db.AddRange(new Shirt { CompanyId = two.Iconic.Company, Title = "a", Club = "Test United", KitType = "test kit" },
                new Shirt { CompanyId = two.Iconic.Company, Title = "b", Club = "Testland", IsCountry = true });
            db.Add(new PlayerShirtSize { Player = new Player { Name = "P", NormalizedName = "p-lookups" }, Size = "L", TeamId = club, CompetitionId = cup, Source = new DataSource { Name = "s-lookups" }, SourceKey = "1" });
            await db.SaveChangesAsync();
        }
        var rows = (await two.Root.GetJsonAsync(Lookups)).EnumerateArray().ToDictionary(r => r.Int("id"));
        Assert.Equal((1, 1, 1, 0), (rows[club].Int("used"), rows[country].Int("used"), rows[kit].Int("used"), rows[cup].Int("used")));
        Assert.Equal((1, 1, "Testland"), (rows[club].Int("sizeRecords"), rows[cup].Int("sizeRecords"), rows[club].Str("country")));

        Task<(int, string)> NoChange(int id, object body) => two.Root.PutAsync($"{Lookups}/{id}", body).RefusedAsync();
        Assert.Equal(404, (await NoChange(99999, new { value = "x" })).Item1);
        Assert.Equal("Value is required.", (await NoChange(club, new { value = "" })).Item2);
        Assert.StartsWith("Choose a country", (await NoChange(club, new { value = "Test United", countryId = club })).Item2);
        Assert.StartsWith("Clubs or competitions belong", (await NoChange(country, new { value = "Testland", isCountry = false })).Item2);
        Assert.Equal("A value can't be its own country.", (await NoChange(country, new { value = "Testland", isCountry = false, countryId = country })).Item2);
        await two.Root.PutJsonAsync($"{Lookups}/{club}", new { value = "Test City", countryId = country, color2 = "#000" });
        Assert.Equal(404, (await two.Root.DeleteAsync($"{Lookups}/99999").RefusedAsync()).Status);
        Assert.StartsWith("1 player shirt-size record(s) use", (await two.Root.DeleteAsync($"{Lookups}/{club}").RefusedAsync()).Message);
        await (await two.Root.DeleteAsync($"{Lookups}/{country}")).ReadAsync();
        using var after = two.Site.Data.Open();
        Assert.Null((await after.Lookups.SingleAsync(l => l.Id == club)).CountryId);
        Assert.Contains("Test City", await two.Ann.GetStringAsync("/api/lookups"));
    }
}
