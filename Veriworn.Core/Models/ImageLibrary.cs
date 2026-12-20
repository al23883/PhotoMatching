using System.Text.Json.Serialization;
using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

// ---------------------------------------------------------------------------
// Where the match photos come from (desktop folder now, Getty Images etc. later).
// ---------------------------------------------------------------------------

public class ImageLibrary
{
    public int Id { get; set; }
    /// <summary>The company the library belongs to.</summary>
    public int CompanyId { get; set; }
    /// <summary>The user who added this library.</summary>
    public string? OwnerId { get; set; }
    public string Name { get; set; } = "";
    public LibraryKind Kind { get; set; } = LibraryKind.Folder;
    /// <summary>Folder path for <see cref="LibraryKind.Folder"/>; search query / collection id for providers.</summary>
    public string Location { get; set; } = "";
    public DateTime? LastIndexedUtc { get; set; }
    public List<SourceImage> Images { get; set; } = [];
}
