namespace Wornprint.Services.Models.Files;

/// <summary>A stored file (a shirt document, say), without its bytes. Url opens it.</summary>
public sealed record ApiStoredFileResponse(
    int Id, string FileName, string ContentType, long Length, string? Description, DateTime CreatedUtc, string? UploadedBy, string Url);
