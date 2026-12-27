using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Storage;
using Veriworn.Tests.Support;

namespace Veriworn.Tests;

/// <summary>Photos that used to be files on disk are copied into the database when it is brought up to date.</summary>
public sealed class LegacyFileImporterTests : IDisposable
{
    private readonly TestDatabase data = new();
    private readonly string root = Directory.CreateTempSubdirectory("veriworn-old-").FullName;
    public void Dispose() { data.Dispose(); Directory.Delete(root, true); }

    private async Task MigrateAsync()
    {
        using var db = data.Open();
        await new LegacyFileImporter(db, new FileStore(db), Options.Create(new StorageOptions()), new HostingEnvironment { ContentRootPath = root }, NullLogger<LegacyFileImporter>.Instance).MigrateAsync();
    }

    [Fact]
    public async Task Photos_on_disk_are_copied_in_and_missing_ones_are_marked()
    {
        await MigrateAsync();   // up to date already: nothing to do
        var managed = Path.Combine(root, "App_Data", "libraries", "1");
        Directory.CreateDirectory(managed);
        string Save(string name, byte[] bytes) { var path = Path.Combine(managed, name); File.WriteAllBytes(path, bytes); return path; }
        using (var db = data.Open())
        {
            var company = new Company { Name = "Old", Slug = "old" };
            db.Add(company);
            await db.SaveChangesAsync();
            var spare = await new FileStore(db).SaveAsync([1], "x", "image/jpeg", StoredFileKind.ShirtPhoto, company.Id);
            var shirt = new Shirt { CompanyId = company.Id, Title = "Old shirt" };
            var library = new ImageLibrary { CompanyId = company.Id, Name = "Uploaded", Kind = LibraryKind.Folder, Location = managed };
            var linked = new ImageLibrary { CompanyId = company.Id, Name = "Linked", Kind = LibraryKind.Folder, Location = Path.Combine(root, "elsewhere") };
            db.AddRange(shirt, library, linked, new ImageLibrary { CompanyId = company.Id, Name = "Blank", Kind = LibraryKind.Folder, Location = " " },
                new ImageLibrary { CompanyId = company.Id, Name = "Bad", Kind = LibraryKind.Folder, Location = "a\0b" });
            await db.SaveChangesAsync();
            for (var i = 0; i < 27; i++) db.Add(new ShirtImage { ShirtId = shirt.Id, FileId = spare.Id, OriginalFileName = i == 0 ? "" : $"{i}.png" });
            for (var i = 0; i < 27; i++) db.Add(new SourceImage { LibraryId = library.Id, ExternalKey = $"{i}.jpg", ContentHash = $"{i}" });
            await db.SaveChangesAsync();
            // The tables as they were: a path for each photo and no stored file yet.
            foreach (var table in new[] { "ShirtImages", "SourceImages" })
#pragma warning disable EF1002 // two fixed names
                await db.Database.ExecuteSqlRawAsync($"PRAGMA foreign_keys=OFF; CREATE TABLE Was AS SELECT *, '' AS FilePath FROM {table}; DROP TABLE {table}; ALTER TABLE Was RENAME TO {table}; UPDATE {table} SET FileId = NULL");
#pragma warning restore EF1002
            var photo = Save("photo.png", TestPhoto.Png(40, 40));
            await db.Database.ExecuteSqlAsync($"UPDATE ShirtImages SET FilePath = {photo} WHERE OriginalFileName <> '2.png'");
            await db.Database.ExecuteSqlAsync($"UPDATE SourceImages SET FilePath = {photo} WHERE ExternalKey <> '3.jpg'");
            await db.Database.ExecuteSqlAsync($"DELETE FROM __EFMigrationsHistory WHERE MigrationId IN ({LegacyFileImporter.StageMigration}, {LegacyFileImporter.FinalMigration})");
        }
        // One is in use by another program: treated as missing.
        var locked = Save("locked.jpg", TestPhoto.Jpeg());
        using (var db = data.Open()) await db.Database.ExecuteSqlAsync($"UPDATE SourceImages SET FilePath = {locked} WHERE ExternalKey = '4.jpg'");
        using (File.Open(locked, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) await MigrateAsync();

        using var after = data.Open();
        Assert.Equal((27, 25), (await after.ShirtImages.CountAsync(i => i.FileId > 1), await after.SourceImages.CountAsync(i => i.FileId != null)));
        Assert.Equal(["3.jpg", "4.jpg"], await after.SourceImages.Where(i => i.Missing).Select(i => i.ExternalKey).OrderBy(k => k).ToListAsync());
        var files = await after.StoredFiles.Where(f => f.Kind == StoredFileKind.ShirtPhoto && f.Id > 1).ToListAsync();
        Assert.Contains(files, f => f.FileName == "photo.png" && f.ContentType == "image/png" && f.Length > 0);
        Assert.Contains(files, f => f.FileName == "2.png" && f.Length == 0);
        Assert.Equal([("Bad", LibraryKind.Folder), ("Blank", LibraryKind.Folder), ("Linked", LibraryKind.Folder), ("Uploaded", LibraryKind.Uploaded)],
            (await after.Libraries.OrderBy(l => l.Name).ToListAsync()).Select(l => (l.Name, l.Kind)));
    }
}
