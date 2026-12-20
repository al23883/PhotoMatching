using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

/// <summary>
/// A file kept in the database: a shirt photo, a shirt document, a match photo, a company logo or a signature. This row
/// holds what the file is and who it belongs to; the bytes are in <see cref="StoredFileContent"/>, so listing files
/// never loads them. Every read and write goes through the one file store (FileStore).
/// </summary>
public class StoredFile
{
    public int Id { get; set; }
    public StoredFileKind Kind { get; set; }
    /// <summary>
    /// The company the file belongs to. Set for everything a company works on (shirt photos and documents, match
    /// photos, logos), so a person's uploads for a shirt stay with the shirt's company. Null only for a person's own
    /// signatures, which go with them from company to company.
    /// </summary>
    public int? CompanyId { get; set; }
    /// <summary>The shirt the file is about (its photos and documents).</summary>
    public int? ShirtId { get; set; }
    /// <summary>The photo library a match photo belongs to.</summary>
    public int? LibraryId { get; set; }
    /// <summary>The person who uploaded it.</summary>
    public string? OwnerId { get; set; }
    /// <summary>The file's name as uploaded (or its path within a library folder).</summary>
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public long Length { get; set; }
    /// <summary>SHA-256 of the bytes, in hex. Also used as the ETag.</summary>
    public string Sha256 { get; set; } = "";
    /// <summary>What the document is, e.g. "Letter from the kit manager" (documents only).</summary>
    public string? Description { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public StoredFileContent? Content { get; set; }
}
