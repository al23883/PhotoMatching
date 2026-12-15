using System.Globalization;
using System.Text;

namespace Wornprint.Data.Services;

/// <summary>Turns a name into a matching key: trimmed, single-spaced, lower-case and without accents.</summary>
public static class NameKey
{
    public static string Normalize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "";
        var decomposed = name.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        var lastWasSpace = false;
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsWhiteSpace(c))
            {
                if (!lastWasSpace) sb.Append(' ');
                lastWasSpace = true;
                continue;
            }
            lastWasSpace = false;
            sb.Append(char.ToLowerInvariant(c));
        }
        // Letters with no decomposed form that people commonly type without the mark.
        return sb.ToString().Replace('ø', 'o').Replace('ł', 'l').Replace('đ', 'd').Replace("ß", "ss").Normalize(NormalizationForm.FormC);
    }

    /// <summary>The name tidied for display: trimmed and with runs of spaces collapsed, but otherwise as written.</summary>
    public static string Tidy(string? name) =>
        string.IsNullOrWhiteSpace(name) ? "" : string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
