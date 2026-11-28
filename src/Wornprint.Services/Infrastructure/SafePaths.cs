namespace Wornprint.Services.Infrastructure;

/// <summary>File-name helpers for saving uploads.</summary>
public static class SafePaths
{
    /// <summary>Turns a browser-supplied relative path into a safe one: no "..", no drive letters, no invalid characters.</summary>
    public static string RelativePath(string? rel, string fallbackName)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var parts = (string.IsNullOrWhiteSpace(rel) ? fallbackName : rel)
            .Split(['/', '\\'],StringSplitOptions.RemoveEmptyEntries)
            .Select(p => new string(p.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim().TrimEnd('.'))
            .Where(p => p.Length > 0 && p != "." && p != "..")
            .ToList();
        if (parts.Count == 0) parts.Add($"{Guid.NewGuid():N}{Path.GetExtension(fallbackName)}");
        return Path.Combine([.. parts]);
    }

    /// <summary>photo.jpg -> photo (2).jpg if the name is already taken.</summary>
    public static string Unique(string path)
    {
        if (!File.Exists(path)) return path;
        var dir = Path.GetDirectoryName(path)!;
        var stem = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);
        for (var n = 2; ; n++)
        {
            var candidate = Path.Combine(dir, $"{stem} ({n}){ext}");
            if (!File.Exists(candidate)) return candidate;
        }
    }
}
