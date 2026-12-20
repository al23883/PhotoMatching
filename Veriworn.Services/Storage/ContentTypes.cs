namespace Veriworn.Services.Storage;

/// <summary>Content types for stored files, by extension.</summary>
public static class ContentTypes
{
    public static readonly string[] DocumentExtensions = [".pdf", ".jpg", ".jpeg", ".png", ".webp", ".gif", ".doc", ".docx", ".txt"];

    public static bool IsDocument(string fileName) => DocumentExtensions.Contains(Path.GetExtension(fileName).ToLowerInvariant());

    public static string For(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".gif" => "image/gif",
        ".pdf" => "application/pdf",
        ".doc" => "application/msword",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".txt" => "text/plain",
        _ => "application/octet-stream",
    };
}
