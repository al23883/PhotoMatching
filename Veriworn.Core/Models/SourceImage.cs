using System.Text.Json.Serialization;
using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

public class SourceImage
{
    public int Id { get; set; }
    public int LibraryId { get; set; }
    [JsonIgnore] public ImageLibrary? Library { get; set; }
    /// <summary>Relative path for folders, the provider's asset id otherwise. Unique within a library.</summary>
    public string ExternalKey { get; set; } = "";
    /// <summary>
    /// The photo, copied into the database when the library is indexed (<see cref="StoredFile"/>, kind
    /// <see cref="StoredFileKind.LibraryPhoto"/>). Null only for a photo that has gone missing and was never stored.
    /// </summary>
    public int? FileId { get; set; }
    [JsonIgnore] public StoredFile? File { get; set; }
    public string ContentHash { get; set; } = "";
    public string? Caption { get; set; }
    public string? EventName { get; set; }
    public DateOnly? EventDate { get; set; }
    public string? Credit { get; set; }
    /// <summary>Where the photo can be seen online (e.g. the agency's page), entered on the report. Reports that show
    /// links instead of photos list this.</summary>
    public string? Url { get; set; }
    public DateTime IndexedUtc { get; set; } = DateTime.UtcNow;
    public bool Missing { get; set; }
    /// <summary>
    /// A 64-bit picture fingerprint (difference hash): near-identical photos, such as a burst taken a second apart,
    /// have hashes only a few bits apart. Filled when the library is indexed.
    /// </summary>
    public long? PictureHash { get; set; }
    /// <summary>
    /// Which side of the shirt the photo shows, picked by a person. It is then compared only with that side of the
    /// shirt. Null (not picked): compared with the whole shirt.
    /// </summary>
    public ShirtView? View { get; set; }
}
