using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Imaging;
using Veriworn.Services.Interfaces;

namespace Veriworn.Services.Storage;

/// <summary>
/// Brings the database up to date at startup and, on the way, copies the photos that used to be kept on disk into it.
/// <para>
/// Migration <see cref="StageMigration"/> adds the stored-file tables (and moves logos and signatures, already in the
/// database, into them) but keeps the old file-path columns; this then copies every shirt photo and match photo still
/// on disk into the database; <see cref="FinalMigration"/> then drops the path columns. A database already past that
/// point just migrates as normal. The files on disk are left where they are: once the API has started, App_Data (and
/// nothing else) can be deleted.
/// </para>
/// </summary>
public class LegacyFileImporter(
    VeriwornDbContext db, IFileStore files, IOptions<StorageOptions> storage, IHostEnvironment env, ILogger<LegacyFileImporter> log)
{
    public const string StageMigration = "20261215120000_MoveFilesIntoDatabase";
    public const string FinalMigration = "20261215120100_DropFilePaths";
    private const int SaveEvery = 25;

    public async Task MigrateAsync(CancellationToken ct = default)
    {
        var pending = (await db.Database.GetPendingMigrationsAsync(ct)).ToList();
        if (pending.Contains(FinalMigration))
        {
            // Only ever moves forward: the stage is either still to come or already applied.
            if (pending.Contains(StageMigration)) await db.GetService<IMigrator>().MigrateAsync(StageMigration, ct);
            await ImportAsync(ct);
        }
        await db.Database.MigrateAsync(ct);
    }

    private sealed record LegacyShirtImage(int Id, string FilePath, string OriginalFileName, int CompanyId, int ShirtId, string? OwnerId);
    private sealed record LegacySourceImage(int Id, string FilePath, string ExternalKey, int CompanyId, int LibraryId, string? OwnerId);
    private sealed record LegacyLibrary(int Id, string Location);

    /// <summary>Copies what is still on disk into the database. Safe to run again: it only picks up rows not yet done.</summary>
    internal async Task ImportAsync(CancellationToken ct)
    {
        var shirtImages = await db.Database.SqlQueryRaw<LegacyShirtImage>(
            "SELECT si.Id, si.FilePath, si.OriginalFileName, s.CompanyId, si.ShirtId, s.OwnerId " +
            "FROM ShirtImages si JOIN Shirts s ON s.Id = si.ShirtId WHERE si.FileId IS NULL").ToListAsync(ct);
        var sourceImages = await db.Database.SqlQueryRaw<LegacySourceImage>(
            "SELECT si.Id, si.FilePath, si.ExternalKey, l.CompanyId, si.LibraryId, l.OwnerId " +
            "FROM SourceImages si JOIN Libraries l ON l.Id = si.LibraryId WHERE si.FileId IS NULL AND si.Missing = 0").ToListAsync(ct);
        if (shirtImages.Count + sourceImages.Count > 0)
            log.LogInformation("Copying {Shirt} shirt photos and {Match} match photos from disk into the database...", shirtImages.Count, sourceImages.Count);

        var missing = 0;
        var batch = new List<(StoredFile File, string Sql, int Id)>();
        foreach (var i in shirtImages)
        {
            // Every shirt photo needs a stored file; one whose file has gone gets an empty one (shown as missing).
            var bytes = await ReadAsync(i.FilePath, ct);
            if (bytes.Length == 0) missing++;
            var name = string.IsNullOrWhiteSpace(i.OriginalFileName) ? Path.GetFileName(i.FilePath) : i.OriginalFileName;
            var file = files.Add(bytes, name, bytes.Length > 0 ? ImageLoader.MediaTypeOf(bytes) : ImageLoader.MediaTypeFor(i.FilePath),
                StoredFileKind.ShirtPhoto, i.CompanyId, shirtId: i.ShirtId, ownerId: i.OwnerId);
            batch.Add((file, "UPDATE ShirtImages SET FileId = {0} WHERE Id = {1}", i.Id));
            if (batch.Count >= SaveEvery) await FlushAsync(batch, ct);
        }
        foreach (var i in sourceImages)
        {
            var bytes = await ReadAsync(i.FilePath, ct);
            if (bytes.Length == 0)
            {
                // A match photo that has gone is marked missing, as indexing would; re-indexing its folder brings it back.
                missing++;
                await db.Database.ExecuteSqlRawAsync("UPDATE SourceImages SET Missing = 1 WHERE Id = {0}", [i.Id], ct);
                continue;
            }
            var file = files.Add(bytes, i.ExternalKey, ImageLoader.MediaTypeOf(bytes), StoredFileKind.LibraryPhoto,
                i.CompanyId, libraryId: i.LibraryId, ownerId: i.OwnerId);
            batch.Add((file, "UPDATE SourceImages SET FileId = {0} WHERE Id = {1}", i.Id));
            if (batch.Count >= SaveEvery) await FlushAsync(batch, ct);
        }
        await FlushAsync(batch, ct);

        // Photo sets uploaded through the browser lived in App_Data\libraries\<id>; their photos are now in the
        // database, so they become uploaded libraries with nothing on disk to re-index from.
        var managed = Path.GetFullPath(Path.Combine(env.ContentRootPath, storage.Value.Root, "libraries")) + Path.DirectorySeparatorChar;
        var libraries = await db.Database.SqlQueryRaw<LegacyLibrary>("SELECT Id, Location FROM Libraries WHERE Kind = 'Folder'").ToListAsync(ct);
        foreach (var l in libraries.Where(l => IsUnder(l.Location, managed)))
            await db.Database.ExecuteSqlRawAsync("UPDATE Libraries SET Kind = 'Uploaded', Location = '' WHERE Id = {0}", [l.Id], ct);

        if (shirtImages.Count + sourceImages.Count > 0)
            log.LogInformation("Copied {Count} photos into the database ({Missing} were no longer on disk).",
                shirtImages.Count + sourceImages.Count - missing, missing);
    }

    private async Task FlushAsync(List<(StoredFile File, string Sql, int Id)> batch, CancellationToken ct)
    {
        if (batch.Count == 0) return;
        await db.SaveChangesAsync(ct);
        foreach (var (file, sql, id) in batch)
        {
            await db.Database.ExecuteSqlRawAsync(sql, [file.Id, id], ct);
            // Let go of the bytes once saved.
            if (file.Content is { } c) db.Entry(c).State = EntityState.Detached;
            db.Entry(file).State = EntityState.Detached;
        }
        batch.Clear();
    }

    private static async Task<byte[]> ReadAsync(string path, CancellationToken ct)
    {
        try { return string.IsNullOrEmpty(path) || !File.Exists(path) ? [] : await File.ReadAllBytesAsync(path, ct); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return []; }
    }

    private static bool IsUnder(string? location, string folder)
    {
        if (string.IsNullOrWhiteSpace(location)) return false;
        try { return (Path.GetFullPath(location).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar).StartsWith(folder, StringComparison.OrdinalIgnoreCase); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return false; }
    }
}
