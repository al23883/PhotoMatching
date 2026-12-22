using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;
using Veriworn.Services.Helpers;
using Veriworn.Services.Investigations;
using Veriworn.Services.Models.Runs;
using Veriworn.Services.Models.Shirts;

namespace Veriworn.Tests;

/// <summary>What the AI should look for is required on every shirt, and leads what the AI is told.</summary>
public class LookForTests
{
    private static async Task<(VeriwornDbContext Db, ShirtService Shirts, RunService Runs, Channel<int> Queue)> SeedAsync(string? notes)
    {
        var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Users.Add(new AppUser { Id = "ann", UserName = "ann" });
        db.Companies.Add(new Company { Id = 1, Name = "Iconic", Slug = "iconic", Members = [new() { UserId = "ann", Role = CompanyRole.CompanyAdmin }] });
        db.Shirts.Add(new Shirt { Id = 10, CompanyId = 1, Title = "Shirt", Notes = notes, MatchOn = "mud" });
        db.Libraries.Add(new ImageLibrary { Id = 5, CompanyId = 1, Name = "Photos" });
        db.ShirtImages.Add(new ShirtImage { Id = 7, ShirtId = 10, FileId = 1 });
        await db.SaveChangesAsync();
        var user = new FakeCurrentUser("ann");
        var company = new CurrentCompany(db, user);
        await company.OpenAsync("iconic");
        var queue = Channel.CreateUnbounded<int>();
        return (db, new ShirtService(db, null!, null!, user, company), new RunService(db, null!, queue, null!, user, company), queue);
    }

    private static ApiShirtRequest Request(string? notes) => new("New", "Arsenal", "2024/25", "Home", "Adidas", "David Raya", "1", "RAYA", notes);

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task A_shirt_cant_be_saved_without_it(string? notes)
    {
        var (db, shirts, _, _) = await SeedAsync("stain");
        using var _1 = db;
        Assert.Equal(LookFor.Required, (await shirts.CreateAsync(Request(notes))).Error?.Message);
        Assert.Equal(LookFor.Required, (await shirts.UpdateAsync(10, Request(notes))).Error?.Message);
        Assert.Equal("stain", (await db.Shirts.AsNoTracking().SingleAsync()).Notes);
    }

    [Fact]
    public async Task Saving_keeps_the_old_match_on_choices()
    {
        var (db, shirts, _, _) = await SeedAsync("stain");
        using var _1 = db;
        Assert.Null((await shirts.UpdateAsync(10, Request(" pull on the left cuff "))).Error);
        var saved = await db.Shirts.AsNoTracking().SingleAsync();
        Assert.Equal("pull on the left cuff", saved.Notes);
        Assert.Equal("mud", saved.MatchOn);
    }

    [Fact]
    public async Task Nothing_paid_for_starts_without_it()
    {
        var (db, shirts, runs, queue) = await SeedAsync(null);
        using var _1 = db;
        Assert.Equal(LookFor.Required, (await runs.CreateAsync(new ApiCreateRunRequest(10, 5))).Error?.Message);
        Assert.Equal(LookFor.Required, (await shirts.BuildFingerprintAsync(10, default)).Error?.Message);
        Assert.False(queue.Reader.TryRead(out var _2));
        Assert.Empty(db.Runs);
    }

    [Fact]
    public void It_is_the_ais_top_priority()
    {
        var text = FingerprintService.DescribeShirt(new Shirt { Notes = "brown stain under the sponsor", MatchOn = "mud" });
        Assert.Contains("top priority", text);
        Assert.Contains("brown stain under the sponsor", text);
        Assert.DoesNotContain("particular attention", text);
    }
}
