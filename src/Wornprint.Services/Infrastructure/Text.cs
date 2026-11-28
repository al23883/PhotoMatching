namespace Wornprint.Services.Infrastructure;

/// <summary>Tidies user-entered text before it is saved.</summary>
public static class Text
{
    /// <summary>Trimmed, or null when blank.</summary>
    public static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>Trimmed and cut to <paramref name="max"/> characters, or null when blank.</summary>
    public static string? Clean(string? s, int max)
    {
        s = s?.Trim();
        return string.IsNullOrEmpty(s) ? null : s.Length > max ? s[..max] : s;
    }

    /// <summary>Identity's error descriptions as one message.</summary>
    public static string Errors(Microsoft.AspNetCore.Identity.IdentityResult result) =>
        string.Join(" ", result.Errors.Select(e => e.Description));
}
