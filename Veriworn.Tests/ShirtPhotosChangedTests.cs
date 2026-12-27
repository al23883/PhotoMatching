using System.Threading.Channels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;
using Veriworn.Services.Models.Runs;
using Veriworn.Services.Models.ShirtImages;
using Veriworn.Services.Storage;

namespace Veriworn.Tests;

/// <summary>Photos added or removed after a shirt was analysed are noticed, and a run can analyse the shirt again first.</summary>
public class ShirtPhotosChangedTests
{
    private static readonly DateTime Analysed = new(2026, 12, 21, 9, 0, 0, DateTimeKind.Utc);

    private static async Task<(VeriwornDbContext Db, FakeCurrentUser User, CurrentCompany Company)> SeedAsync()
    {
        var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Users.Add(new AppUser { Id = "ann", UserName = "ann" });
        db.Companies.Add(new Company { Id = 1, Name = "Iconic", Slug = "iconic", Members = [new() { UserId = "ann", Role = CompanyRole.CompanyAdmin }] });
        db.Shirts.Add(new Shirt { Id = 10, CompanyId = 1, Title = "Shirt", Notes = "stain on the hem", FingerprintStatus = FingerprintStatus.Ready, FingerprintUtc = Analysed });
        db.Libraries.Add(new ImageLibrary { Id = 5, CompanyId = 1, Name = "Photos" });
        db.ShirtImages.Add(new ShirtImage { Id = 7, ShirtId = 10, FileId = 1 });
        await db.SaveChangesAsync();
        var user = new FakeCurrentUser("ann");
        var company = new CurrentCompany(db, user);
        await company.OpenAsync("iconic");
        return (db, user, company);
    }

    [Theory]
    [InlineData(FingerprintStatus.Ready, null, false)]   // nothing recorded
    [InlineData(FingerprintStatus.Ready, -5, false)]     // changed, then analysed
    [InlineData(FingerprintStatus.Ready, 5, true)]
    [InlineData(FingerprintStatus.None, 5, false)]       // the run analyses it anyway
    public void Changed_means_after_the_last_analysis(FingerprintStatus status, int? minutesAfter, bool changed) =>
        Assert.Equal(changed, new Shirt { FingerprintStatus = status, FingerprintUtc = Analysed,
            PhotosChangedUtc = minutesAfter is { } m ? Analysed.AddMinutes(m) : null }.PhotosChanged);

    [Fact]
    public async Task Uploading_a_photo_is_noticed()
    {
        var (db, user, company) = await SeedAsync();
        using var _ = db;
        var photo = Support.TestPhoto.Jpeg();
        var file = new FormFile(new MemoryStream(photo), 0, photo.Length, "files", "back.jpg");
        var shirts = new ShirtService(db, new FileStore(db), null!, user, company);
        await shirts.UploadImagesAsync(10, new ApiUploadShirtImagesRequest("Back", null, [file]));
        Assert.Equal(2, await db.ShirtImages.CountAsync(i => i.ShirtId == 10));
        Assert.True((await db.Shirts.AsNoTracking().SingleAsync()).PhotosChanged);
    }

    [Theory]
    [InlineData(true, FingerprintStatus.None)]
    [InlineData(false, FingerprintStatus.Ready)]
    public async Task A_run_analyses_the_shirt_again_only_when_asked(bool reanalyse, FingerprintStatus expected)
    {
        var (db, user, company) = await SeedAsync();
        using var _ = db;
        var queue = Channel.CreateUnbounded<int>();
        await new RunService(db, null!, queue, null!, user, company).CreateAsync(new ApiCreateRunRequest(10, 5, Reanalyse: reanalyse));
        Assert.True(queue.Reader.TryRead(out var _));
        Assert.Equal(expected, (await db.Shirts.AsNoTracking().SingleAsync()).FingerprintStatus);
    }
}
