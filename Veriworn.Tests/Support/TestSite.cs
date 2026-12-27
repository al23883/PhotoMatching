using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Interfaces;

namespace Veriworn.Tests.Support;

/// <summary>
/// The whole API, as it really starts, on a throwaway database and with Claude and the spider faked. It starts in an empty
/// folder, so no appsettings of this machine (nor the database they name) is ever read.
/// </summary>
public sealed class TestSite : WebApplicationFactory<Veriworn.API.Controllers.AuthController>
{
    public const string Password = "correct-horse-1";
    private readonly string folder = Directory.CreateTempSubdirectory("veriworn-tests-").FullName;

    public TestDatabase Data { get; } = new();
    public FakeVision Vision { get; } = new();
    public FakeSpiderJob Spider { get; } = new();

    /// <summary>"Development" shows errors and leaves https alone; anything else behaves as the live site does.</summary>
    public string Environment { get; init; } = "Development";

    /// <summary>Settings to start with, e.g. a low rate limit.</summary>
    public Dictionary<string, string> Settings { get; init; } = [];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(Path.Combine(folder, "wwwroot", "assets"));
        File.WriteAllText(Path.Combine(folder, "wwwroot", "index.html"), "<!doctype html><title>Veriworn</title>");
        File.WriteAllText(Path.Combine(folder, "wwwroot", "assets", "app-1.js"), "1");
        File.WriteAllText(Path.Combine(folder, "wwwroot", "favicon.svg"), "<svg/>");
        builder.UseContentRoot(folder);
        builder.UseWebRoot(Path.Combine(folder, "wwwroot"));
        builder.UseSetting(WebHostDefaults.StaticWebAssetsKey, Path.Combine(folder, "none.json"));   // the web app above, not a built one
        builder.UseEnvironment(Environment);
        // Tests sign in far more often than people do.
        builder.UseSetting("RateLimits:SignInPerMinute", "100000");
        builder.UseSetting("RateLimits:AllPerMinute", "1000000");
        foreach (var (key, value) in Settings) builder.UseSetting(key, value);
        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll<DbContextOptions<VeriwornDbContext>>();
            s.RemoveAll<IDbContextOptionsConfiguration<VeriwornDbContext>>();
            s.AddDbContext<VeriwornDbContext>(Data.Configure);
            s.AddSingleton<IClaudeVisionClient>(Vision);
            s.AddSingleton<ISpiderJob>(Spider);
            s.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());   // no keys left in this machine's profile
        });
    }

    /// <summary>Adds an account; every one has <see cref="Password"/>.</summary>
    public async Task<AppUser> AddUserAsync(string email, bool admin = false, params (int Company, CompanyRole Role)[] companies)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser { UserName = email, Email = email, DisplayName = email.Split('@')[0] };
        Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        if (admin) await users.AddToRoleAsync(user, Roles.Admin);
        var db = scope.ServiceProvider.GetRequiredService<VeriwornDbContext>();
        db.CompanyMembers.AddRange(companies.Select(c => new CompanyMember { CompanyId = c.Company, UserId = user.Id, Role = c.Role }));
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>A browser: it keeps its cookies.</summary>
    public HttpClient Browser() => CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>A browser that has signed in.</summary>
    public async Task<HttpClient> SignInAsync(string email, string password = Password)
    {
        var browser = Browser();
        var response = await browser.PostAsync("/api/auth/login", Json.Body(new { email, password }));
        Assert.True(response.IsSuccessStatusCode, $"{email} couldn't sign in: {response.StatusCode}");
        return browser;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        Data.Dispose();
        try { Directory.Delete(folder, true); } catch (IOException) { }
    }
}
