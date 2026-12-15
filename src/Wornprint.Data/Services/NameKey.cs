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

    // Words that sit around a team or competition name without telling it apart: "Arsenal FC", "SC Freiburg", "The FA Cup".
    private static readonly HashSet<string> Filler = ["fc", "afc", "cf", "sc", "ac", "cd", "sv", "fk", "sk", "bk", "club", "football", "the"];

    private static readonly Dictionary<string, string> Spelled = new() { ["utd"] = "united", ["st"] = "saint", ["&"] = "and" };

    /// <summary>
    /// A looser key than <see cref="Normalize"/> for a second try: punctuation gone, "&amp;" as "and", "Utd" as "United",
    /// and club-type words ("FC", "AFC", "SC") and one- or two-digit numbers ("1. FC Köln") dropped. Two different
    /// names can share a loose key, so a match on it only counts when there is a single candidate.
    /// </summary>
    public static string Loose(string? name)
    {
        // Dots and apostrophes join up ("F.C." is "fc", "O'Neills" is "oneills"); other punctuation separates words.
        var key = Normalize(name).Replace(".", "").Replace("'", "").Replace("’", "").Replace("&", " & ");
        var words = new StringBuilder(key.Length);
        foreach (var c in key) words.Append(char.IsLetterOrDigit(c) || c == '&' ? c : ' ');
        var kept = words.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => Spelled.GetValueOrDefault(w, w))
            .Where(w => !Filler.Contains(w) && !(w.Length <= 2 && w.All(char.IsDigit)));
        return string.Join(' ', kept);
    }

    /// <summary>The name tidied for display: trimmed and with runs of spaces collapsed, but otherwise as written.</summary>
    public static string Tidy(string? name) =>
        string.IsNullOrWhiteSpace(name) ? "" : string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
