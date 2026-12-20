using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Imaging;
using Veriworn.Services.Interfaces;

namespace Veriworn.Services.Sources;

/// <summary>
/// Reads every image under a folder (recursively). Event metadata, in order of preference:
///   1. A sidecar JSON next to the image (photo.jpg.json or photo.json): { "event": "...", "date": "2024-05-19", "caption": "...", "credit": "..." }
///   2. An "event.json" in the image's folder with the same fields (applies to every image in that folder).
///   3. The folder name, e.g. "2024-05-19 Arsenal v Everton" gives a date and event name.
/// The match photos' own content (scoreboards, opposition, weather) is also read by the scan stage.
/// </summary>
public partial class FolderImageSourceProvider : IImageSourceProvider
{
    public LibraryKind Kind => LibraryKind.Folder;

    public async IAsyncEnumerable<SourceImageDescriptor> ListAsync(
        ImageLibrary library, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var root = Environment.ExpandEnvironmentVariables(library.Location);
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException($"Folder not found: {root}");

        var folderMeta = new Dictionary<string, Meta?>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Order())
        {
            ct.ThrowIfCancellationRequested();
            if (!ImageLoader.IsSupported(file)) continue;

            var dir = Path.GetDirectoryName(file)!;
            if (!folderMeta.TryGetValue(dir, out var fromFolder))
                folderMeta[dir] = fromFolder = await ReadMetaAsync(Path.Combine(dir, "event.json"), ct) ?? FromFolderName(dir, root);

            var sidecar = await ReadMetaAsync(file + ".json", ct)
                ?? await ReadMetaAsync(Path.ChangeExtension(file, ".json"), ct);

            yield return new SourceImageDescriptor(
                ExternalKey: Path.GetRelativePath(root, file),
                LocalPath: file,
                Caption: sidecar?.Caption ?? fromFolder?.Caption,
                EventName: sidecar?.Event ?? fromFolder?.Event,
                EventDate: ParseDate(sidecar?.Date) ?? ParseDate(fromFolder?.Date),
                Credit: sidecar?.Credit ?? fromFolder?.Credit);
        }
    }

    /// <summary>
    /// The game and date for an uploaded photo, from the folder it was in ("2024-05-19 Arsenal v Everton/photo.jpg"),
    /// the same way a linked folder's sub-folders are read. Nulls when the photo wasn't in a folder.
    /// </summary>
    public static (string? EventName, DateOnly? EventDate) EventFromRelativePath(string relativePath)
    {
        var dir = Path.GetDirectoryName(relativePath);
        if (string.IsNullOrEmpty(dir)) return (null, null);
        var meta = FromName(Path.GetFileName(dir));
        return (meta?.Event, ParseDate(meta?.Date));
    }

    private sealed record Meta(string? Event, string? Date, string? Caption, string? Credit);

    private static async Task<Meta?> ReadMetaAsync(string path, CancellationToken ct)
    {
        if (!File.Exists(path)) return null;
        try
        {
            await using var s = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<Meta>(s, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, ct);
        }
        catch (JsonException) { return null; }
    }

    private static Meta? FromFolderName(string dir, string root)
    {
        if (string.Equals(Path.GetFullPath(dir).TrimEnd('\\'), Path.GetFullPath(root).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            return null;
        return FromName(Path.GetFileName(dir));
    }

    private static Meta FromName(string name)
    {
        var m = DatePrefix().Match(name);
        if (m.Success)
            return new Meta(name[m.Length..].Trim(' ', '-', '_'), m.Groups[1].Value, null, null);
        return new Meta(name, null, null, null);
    }

    private static DateOnly? ParseDate(string? s) =>
        DateOnly.TryParse(s, CultureInfo.InvariantCulture, out var d) ? d
        : DateOnly.TryParseExact(s, ["yyyy-MM-dd", "yyyyMMdd", "dd-MM-yyyy", "dd.MM.yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d
        : null;

    [GeneratedRegex(@"^(\d{4}-\d{2}-\d{2}|\d{8})")]
    private static partial Regex DatePrefix();
}
