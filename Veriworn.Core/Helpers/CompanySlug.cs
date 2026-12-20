using System.Globalization;
using System.Text;

namespace Veriworn.Core.Helpers;

/// <summary>
/// A company's name in web addresses, e.g. "iconic-football-shirts" in /iconic-football-shirts/shirts. It decides which
/// company a request is for, so it is unique, and can't be a word the site uses for an address of its own.
/// </summary>
public static class CompanySlug
{
    public const int MaxLength = 60;
    public const int MinLength = 2;

    /// <summary>First parts of the site's own addresses (see the web app's routes), and a few kept back for later.</summary>
    private static readonly HashSet<string> Reserved =
    [
        "about", "accuracy", "admin", "api", "app", "assets", "companies", "company", "dashboard", "data", "grading-guide",
        "help", "libraries", "login", "logout", "new", "profile", "results", "runs", "settings", "setup", "shirt-sizes",
        "shirts", "signup", "verify",
    ];

    public static bool IsReserved(string slug) => Reserved.Contains(slug);

    /// <summary>What's wrong with an address name someone has typed, or null when it can be used.</summary>
    public static string? Problem(string slug)
    {
        if (slug.Length is < MinLength or > MaxLength) return $"The web address name must be {MinLength} to {MaxLength} characters.";
        if (slug.Any(c => c is not ((>= 'a' and <= 'z') or (>= '0' and <= '9') or '-')) || slug[0] == '-' || slug[^1] == '-' || slug.Contains("--"))
            return "The web address name can only use lowercase letters, numbers and single dashes between them.";
        return IsReserved(slug) ? $"\"{slug}\" is used by the site itself. Choose another web address name." : null;
    }

    /// <summary>An address name made from a company's name: "Müller &amp; Söhne Ltd" gives "muller-sohne-ltd".</summary>
    public static string From(string name)
    {
        var sb = new StringBuilder();
        foreach (var ch in name.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark || ch is '\'' or '’') continue;
            var c = char.ToLowerInvariant(ch);
            if (c is (>= 'a' and <= 'z') or (>= '0' and <= '9')) sb.Append(c);
            else if (sb.Length > 0 && sb[^1] != '-') sb.Append('-');
        }
        var slug = sb.ToString();
        if (slug.Length > MaxLength) slug = slug[..MaxLength];
        slug = slug.Trim('-');
        if (slug.Length == 0) return "new-company";
        return slug.Length < MinLength || IsReserved(slug) ? $"{slug}-shirts" : slug;
    }

    /// <summary>The same name with a number on the end, for when it is taken: "acme" then "acme-2".</summary>
    public static string Numbered(string slug, int n)
    {
        var end = $"-{n}";
        return (slug.Length + end.Length > MaxLength ? slug[..(MaxLength - end.Length)].TrimEnd('-') : slug) + end;
    }
}
