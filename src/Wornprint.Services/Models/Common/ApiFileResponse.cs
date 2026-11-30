namespace Wornprint.Services.Models.Common;

/// <summary>
/// A file to send back: either a file on disk (<see cref="PhysicalPath"/>) or bytes in memory (<see cref="Content"/>).
/// </summary>
public sealed record ApiFileResponse(string ContentType, string? PhysicalPath = null, byte[]? Content = null)
{
    /// <summary>Send "Cache-Control: private, no-cache" so the browser checks the file is still current.</summary>
    public bool NoCache { get; init; }

    /// <summary>An ETag (without quotes); an unchanged file then comes back as 304.</summary>
    public string? ETag { get; init; }

    /// <summary>Send as a download with this file name (Content-Disposition: attachment).</summary>
    public string? DownloadName { get; init; }
}
