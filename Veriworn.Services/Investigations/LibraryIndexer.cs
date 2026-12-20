using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Imaging;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Storage;

namespace Veriworn.Services.Investigations;

/// <summary>
/// Brings a library's SourceImage rows in line with what its provider currently offers, copying each new or changed
/// photo into the database (<see cref="FileStore"/>). The folder is only where photos are copied from: runs and reports
/// read the stored copies. Uploaded libraries are already in the database, so indexing one only refreshes its date.
/// </summary>
public class LibraryIndexer(VeriwornDbContext db, IFileStore files, IEnumerable<IImageSourceProvider> providers) : ILibraryIndexer
{
    /// <summary>New photos are saved in batches so a big folder never holds more than this many in memory.</summary>
    private const int SaveEvery = 25;

    public async Task<IndexSummary> IndexAsync(int libraryId, CancellationToken ct)
    {
        var library = await db.Libraries.FirstOrDefaultAsync(l => l.Id == libraryId, ct)
            ?? throw new KeyNotFoundException($"Library {libraryId} not found.");
        if (library.Kind == LibraryKind.Uploaded)
        {
            library.LastIndexedUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            var count = await db.SourceImages.CountAsync(i => i.LibraryId == libraryId && !i.Missing, ct);
            return new IndexSummary(count, 0, 0, 0);
        }
        var provider = providers.FirstOrDefault(p => p.Kind == library.Kind)
            ?? throw new NotSupportedException($"No provider registered for {library.Kind}.");

        var existing = await db.SourceImages.Where(i => i.LibraryId == libraryId)
            .ToDictionaryAsync(i => i.ExternalKey, StringComparer.OrdinalIgnoreCase, ct);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var replaced = new List<int?>();
        var pending = new List<StoredFile>();
        int added = 0, updated = 0;

        await foreach (var d in provider.ListAsync(library, ct))
        {
            seen.Add(d.ExternalKey);
            byte[] bytes;
            try { bytes = await File.ReadAllBytesAsync(d.LocalPath, ct); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { seen.Remove(d.ExternalKey); continue; }
            var hash = ImageLoader.Hash(bytes);

            if (!existing.TryGetValue(d.ExternalKey, out var img))
            {
                db.SourceImages.Add(img = new SourceImage { LibraryId = libraryId, ExternalKey = d.ExternalKey });
                added++;
            }
            else if (img.ContentHash != hash || img.EventName != d.EventName || img.EventDate != d.EventDate || img.Missing || img.FileId is null)
            {
                updated++;
            }

            // Only new or changed photos are copied in; an unchanged photo keeps its stored copy.
            if (img.FileId is null || img.ContentHash != hash)
            {
                if (img.FileId is not null) replaced.Add(img.FileId);
                if (img.ContentHash != hash) img.View = null;   // a different picture: the view picked for the old one may be wrong
                img.File = files.Add(bytes, d.ExternalKey, ImageLoader.MediaTypeOf(bytes), StoredFileKind.LibraryPhoto,
                    library.CompanyId, libraryId: libraryId, ownerId: library.OwnerId);
                img.PictureHash = ImageLoader.PictureHash(bytes);
                pending.Add(img.File);
            }
            img.ContentHash = hash;
            img.Caption = d.Caption;
            img.EventName = d.EventName;
            img.EventDate = d.EventDate;
            img.Credit = d.Credit;
            img.Missing = false;
            img.IndexedUtc = DateTime.UtcNow;

            if (pending.Count >= SaveEvery) await FlushAsync(pending, ct);
        }

        var missing = existing.Values.Where(i => !seen.Contains(i.ExternalKey)).ToList();
        foreach (var m in missing) m.Missing = true;

        library.LastIndexedUtc = DateTime.UtcNow;
        await FlushAsync(pending, ct);
        // The old copies of changed photos are no longer pointed at by anything.
        await files.DeleteAsync(replaced, ct);
        return new IndexSummary(seen.Count, added, updated, missing.Count);
    }

    /// <summary>Saves, then lets go of the saved photos' bytes so they can be freed.</summary>
    private async Task FlushAsync(List<StoredFile> pending, CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        foreach (var f in pending)
            if (f.Content is { } c) { db.Entry(c).State = EntityState.Detached; f.Content = null; }
        pending.Clear();
    }
}
