using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Core.Sources;
using Wornprint.Core.Vision;

namespace Wornprint.Data.Services;

public sealed record IndexSummary(int Total, int Added, int Updated, int Missing);

/// <summary>Brings a library's SourceImage rows in line with what its provider currently offers.</summary>
public class LibraryIndexer(WornprintDbContext db, IEnumerable<IImageSourceProvider> providers)
{
    public async Task<IndexSummary> IndexAsync(int libraryId, CancellationToken ct)
    {
        var library = await db.Libraries.FirstOrDefaultAsync(l => l.Id == libraryId, ct)
            ?? throw new KeyNotFoundException($"Library {libraryId} not found.");
        var provider = providers.FirstOrDefault(p => p.Kind == library.Kind)
            ?? throw new NotSupportedException($"No provider registered for {library.Kind}.");

        var existing = await db.SourceImages.Where(i => i.LibraryId == libraryId)
            .ToDictionaryAsync(i => i.ExternalKey, StringComparer.OrdinalIgnoreCase, ct);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int added = 0, updated = 0;

        await foreach (var d in provider.ListAsync(library, ct))
        {
            seen.Add(d.ExternalKey);
            var hash = ImageLoader.Hash(d.LocalPath);
            if (!existing.TryGetValue(d.ExternalKey, out var img))
            {
                db.SourceImages.Add(img = new SourceImage { LibraryId = libraryId, ExternalKey = d.ExternalKey });
                added++;
            }
            else if (img.ContentHash != hash || img.EventName != d.EventName || img.EventDate != d.EventDate || img.Missing)
            {
                updated++;
            }
            img.FilePath = d.LocalPath;
            // The picture fingerprint (for spotting burst shots) only needs working out for new or changed photos.
            if (img.PictureHash is null || img.ContentHash != hash) img.PictureHash = ImageLoader.PictureHash(d.LocalPath);
            img.ContentHash = hash;
            img.Caption = d.Caption;
            img.EventName = d.EventName;
            img.EventDate = d.EventDate;
            img.Credit = d.Credit;
            img.Missing = false;
            img.IndexedUtc = DateTime.UtcNow;
        }

        var missing = existing.Values.Where(i => !seen.Contains(i.ExternalKey)).ToList();
        foreach (var m in missing) m.Missing = true;

        library.LastIndexedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return new IndexSummary(seen.Count, added, updated, missing.Count);
    }
}
