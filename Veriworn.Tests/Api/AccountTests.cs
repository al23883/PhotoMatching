using System.Net;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Tests.Support;

namespace Veriworn.Tests.Api;

/// <summary>The first account on an empty site, signing in and out, and changing a password.</summary>
public sealed class AccountTests
{
    private const string First = "first@test.local";

    [Theory]
    [InlineData("Iconic", "Ann", "Iconic")]
    [InlineData(null, "Ann", "Ann")]
    [InlineData(" ", " ", First)]
    [InlineData(null, null, First)]
    public async Task The_first_account_runs_the_site(string? company, string? name, string called)
    {
        await using var site = new TestSite();
        var http = site.Browser();
        // A company left with nobody in it, from before there were accounts.
        using (var db = site.Data.Open()) { db.Companies.Add(new Company { Name = "Orphan", Slug = "orphan" }); await db.SaveChangesAsync(); }
        Assert.True((await http.GetJsonAsync("/api/auth/setup")).GetProperty("needsSetup").GetBoolean());
        Assert.Equal((400, "Email and password are required."), await http.PostAsync("/api/auth/register", new { email = "", password = "x" }).RefusedAsync());
        Assert.Equal(400, (await http.PostAsync("/api/auth/register", new { email = First, password = "short" }).RefusedAsync()).Status);
        var me = await http.PostJsonAsync("/api/auth/register", new { email = First, password = TestSite.Password, displayName = name, companyName = company });
        Assert.True(me.GetProperty("isAdmin").GetBoolean());
        Assert.Equal(new[] { called, "Orphan" }.Order(), me.GetProperty("companies").EnumerateArray().Select(c => c.Str("name")!).Order());
        Assert.False((await http.GetJsonAsync("/api/auth/setup")).GetProperty("needsSetup").GetBoolean());
        Assert.Equal(400, (await site.Browser().PostAsync("/api/auth/register", new { email = "b@test.local", password = TestSite.Password }).RefusedAsync()).Status);
        using var after = site.Data.Open();
        Assert.Equal(2, await after.CompanyMembers.CountAsync(m => m.Role == CompanyRole.CompanyAdmin));
    }

    [Fact]
    public async Task A_very_long_company_name_is_shortened()
    {
        await using var site = new TestSite();
        var me = await site.Browser().PostJsonAsync("/api/auth/register", new { email = First, password = TestSite.Password, companyName = new string('x', 300) });
        Assert.Equal(200, me.GetProperty("companies")[0].Str("name")!.Length);
    }

    [Fact]
    public async Task Signing_out_and_changing_a_password()
    {
        await using var site = new TestSite();
        await site.AddUserAsync(First);
        var http = await site.SignInAsync(First);
        Assert.Equal(First, (await http.GetJsonAsync("/api/auth/me")).Str("email"));
        Task<(int Status, string Message)> Change(string? now, string? next) => http.PostAsync("/api/auth/password", new { currentPassword = now, newPassword = next }).RefusedAsync();
        Assert.Equal("Your current password isn't right.", (await Change(null, "another-pass-2")).Message);
        Assert.Equal("Choose a password you're not already using.", (await Change(TestSite.Password, TestSite.Password)).Message);
        Assert.Equal(400, (await Change(TestSite.Password, null)).Status);
        await http.PostJsonAsync("/api/auth/password", new { currentPassword = TestSite.Password, newPassword = "another-pass-2" });
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/auth/me")).StatusCode);   // still signed in here
        for (var i = 0; i < 4; i++) await Change("wrong", "x");
        Assert.StartsWith("Too many wrong passwords.", (await Change("wrong", "x")).Message);
        await http.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.PostAsync("/api/auth/logout", null)).StatusCode);
    }

    /// <summary>Failed sign-ins are logged against the person, and never with what was typed when that isn't an email address.</summary>
    [Fact]
    public async Task Failed_sign_ins_are_logged_without_what_was_typed()
    {
        await using var site = new TestSite();
        var user = await site.AddUserAsync(First);
        foreach (var email in new[] { First, "stranger@test.local", "my-secret-password", null })
            await site.Browser().PostAsync("/api/auth/login", new { email, password = "wrong" });
        using var db = site.Data.Open();
        var rows = await db.AuditEvents.OrderBy(e => e.Id).ToListAsync();
        Assert.Equal([(user.Id, First), (null, "stranger@test.local"), (null, "(not an email address)")], rows.Select(r => (r.UserId, r.UserEmail)));
        Assert.All(rows, r => Assert.False(r.Succeeded || r.DeveloperInformation!.Contains("wrong") || r.DeveloperInformation.Contains("my-secret")));
        Assert.Equal(2, rows[2].Count);   // the same again a moment later is counted, not repeated
    }
}
