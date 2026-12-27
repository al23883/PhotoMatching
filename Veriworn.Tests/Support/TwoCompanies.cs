using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Storage;

namespace Veriworn.Tests.Support;

/// <summary>
/// The live site with two companies on it, each with one of everything (<see cref="Holdings"/>), and people: ann works at
/// Iconic, boss runs Iconic, bob runs Other, and root looks after the whole site.
/// </summary>
public sealed class TwoCompanies : IAsyncLifetime
{
    public TestSite Site { get; } = new();
    public Holdings Iconic { get; private set; } = null!;
    public Holdings Other { get; private set; } = null!;
    public HttpClient Nobody { get; private set; } = null!;
    public HttpClient Ann { get; private set; } = null!;
    public HttpClient Boss { get; private set; } = null!;
    public HttpClient Bob { get; private set; } = null!;
    public HttpClient Root { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Nobody = Site.Browser();
        using (var db = Site.Data.Open())
        {
            Iconic = await SeedAsync(db, "Iconic", "iconic", "TM-100001");
            Other = await SeedAsync(db, "Other", "other", "TM-200002");
        }
        var ann = await Site.AddUserAsync("ann@test.local", companies: (Iconic.Company, CompanyRole.User));
        await Site.AddUserAsync("boss@test.local", companies: (Iconic.Company, CompanyRole.CompanyAdmin));
        var bob = await Site.AddUserAsync("bob@test.local", companies: (Other.Company, CompanyRole.CompanyAdmin));
        await Site.AddUserAsync("root@test.local", admin: true);
        Iconic = Iconic with { Member = ann.Id };
        using (var db = Site.Data.Open()) Other = Other with { Signature = await SignatureAsync(db, bob.Id), Member = bob.Id };
        Ann = await Site.SignInAsync("ann@test.local");
        Boss = await Site.SignInAsync("boss@test.local");
        Bob = await Site.SignInAsync("bob@test.local");
        Root = await Site.SignInAsync("root@test.local");
    }

    public async Task DisposeAsync() => await Site.DisposeAsync();

    public static async Task<int> SignatureAsync(VeriwornDbContext db, string userId)
    {
        var file = await new FileStore(db).SaveAsync(TestPhoto.Png(200, 80), "signature.png", "image/png", StoredFileKind.UserSignature, null, ownerId: userId);
        var signature = new UserSignature { OwnerId = userId, Label = "Mine", SignerName = "Sam Signer", SignerRole = "Head of Authentication", FileId = file.Id, IsDefault = true };
        db.Signatures.Add(signature);
        await db.SaveChangesAsync();
        return signature.Id;
    }

    public static async Task<Holdings> SeedAsync(VeriwornDbContext db, string name, string slug, string reference)
    {
        var files = new FileStore(db);
        var company = new Company { Name = name, Slug = slug, PrimaryColor = "#123D26" };
        db.Companies.Add(company);
        await db.SaveChangesAsync();
        var cid = company.Id;
        var logo = await files.SaveAsync(TestPhoto.Png(120, 60), "logo.png", "image/png", StoredFileKind.CompanyLogo, cid);
        company.LogoFileId = logo.Id;

        var shirt = new Shirt { CompanyId = cid, Title = $"{name} secret shirt", Club = "Leeds", Season = "1974/75", PlayerName = "Eddie Gray", Notes = "stain on the hem",
            CustomerFirstName = $"{name}Customer", FingerprintStatus = FingerprintStatus.Ready, FingerprintUtc = DateTime.UtcNow };
        db.Shirts.Add(shirt);
        var library = new ImageLibrary { CompanyId = cid, Name = $"{name} secret photos", Kind = LibraryKind.Uploaded };
        var folder = new ImageLibrary { CompanyId = cid, Name = $"{name} linked", Kind = LibraryKind.Folder, Location = $@"D:\secret\{slug}" };
        db.Libraries.AddRange(library, folder);
        await db.SaveChangesAsync();

        var front = await files.SaveAsync(TestPhoto.Jpeg(shade: 40), "front.jpg", "image/jpeg", StoredFileKind.ShirtPhoto, cid, shirt.Id);
        var document = await files.SaveAsync("private letter"u8.ToArray(), "letter.txt", "text/plain", StoredFileKind.ShirtDocument, cid, shirt.Id);
        var match = await files.SaveAsync(TestPhoto.Jpeg(shade: 160), "match.jpg", "image/jpeg", StoredFileKind.LibraryPhoto, cid, libraryId: library.Id);
        var image = new ShirtImage { ShirtId = shirt.Id, FileId = front.Id, OriginalFileName = "front.jpg", View = ShirtView.Front };
        var source = new SourceImage { LibraryId = library.Id, ExternalKey = "Final/match.jpg", FileId = match.Id, ContentHash = slug, EventName = "Final", EventDate = new DateOnly(1975, 5, 28) };
        db.AddRange(image, source);
        await db.SaveChangesAsync();

        var feature = new ShirtFeature { ShirtId = shirt.Id, Category = FeatureCategory.MudOrStain, Region = "hem", Description = $"{name} stain", RefImageId = image.Id, RefBox = "100,100,200,200" };
        var run = new InvestigationRun { CompanyId = cid, ShirtId = shirt.Id, LibraryId = library.Id, Status = RunStatus.Completed, TotalImages = 1, ScannedImages = 1, CandidateCount = 1, ComparedCount = 1, FinishedUtc = DateTime.UtcNow };
        db.AddRange(feature, run);
        await db.SaveChangesAsync();
        var sighting = new Sighting { RunId = run.Id, SourceImageId = source.Id, PositionInFrame = "centre", IsCandidate = true, ShirtBox = "100,100,800,800", KitMatchesTarget = "Yes", IdentityMatchesTarget = "Yes", ViewAngle = "Front" };
        var comparison = new Comparison { Sighting = sighting, Verdict = MatchVerdict.Match, Score = 90, Assessment = $"{name} assessment",
            Findings = [new() { ShirtFeatureId = feature.Id, Result = FindingResult.Consistent, Certainty = "High", Observation = $"{name} finding", MatchBox = "200,200,100,100" }] };
        db.AddRange(comparison, new ImageScan { RunId = run.Id, SourceImageId = source.Id, ContentHash = slug, Succeeded = true },
            new AiLog { CompanyId = cid, ShirtId = shirt.Id, RunId = run.Id, Stage = "scan", RequestJson = $"\"{name} prompt\"", StartedUtc = DateTime.UtcNow });
        var report = new ShirtReport { ShirtId = shirt.Id, CompanyId = cid, Reference = reference, Issue = 1, SnapshotJson = Snapshot,
            Issues = [new() { Issue = 1, SnapshotJson = Snapshot, Headline = "Grade 9" }] };
        db.Add(report);
        await db.SaveChangesAsync();
        return new Holdings(cid, slug, name, shirt.Id, image.Id, source.Id, library.Id, folder.Id, run.Id, comparison.Id, feature.Id,
            document.Id, front.Id, match.Id, db.AiLogs.Single(l => l.CompanyId == cid).Id, reference);
    }

    private const string Snapshot = """{"title":"","headline":"Grade 9","keyEvidence":[],"summary":[],"evidence":[],"games":[],"notes":[],"differences":[]}""";
}
