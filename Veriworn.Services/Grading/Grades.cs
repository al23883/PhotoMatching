using Veriworn.Core.Enum;
using Veriworn.Services.Matching;

namespace Veriworn.Services.Grading;

/// <summary>How each grade is written: the same on the report, the certificate and the verify page.</summary>
public static class Grades
{
    /// <summary>Photo-matched in at least this many match images (from one game) for 10★.</summary>
    public const int IconicPhotos = GameScorer.FullMatchPhotos;

    /// <summary>The grade as it is printed large: "10★", "10", "9", "8" or "AUTHENTIC".</summary>
    public static string Label(Grade g) => g switch
    {
        Grade.Iconic => "10★",
        Grade.Proven => "10",
        Grade.Matched => "9",
        Grade.Issued => "8",
        _ => "AUTHENTIC",
    };

    /// <summary>The grade's name on the scale: "Iconic", "Proven", "Matched", "Issued", or "Shirt" under AUTHENTIC.</summary>
    public static string Name(Grade g) => g switch
    {
        Grade.Iconic => "Iconic",
        Grade.Proven => "Proven",
        Grade.Matched => "Matched",
        Grade.Issued => "Issued",
        _ => "Shirt",
    };

    /// <summary>The grade with its name, as in the Result table: "10★ Iconic", "Authentic · Shirt".</summary>
    public static string Full(Grade g) => g == Grade.Authentic ? "Authentic · Shirt" : $"{Label(g)} {Name(g)}";

    /// <summary>The name under a grade set by hand, in place of the scale's: those names say what was photo-matched.</summary>
    public const string ManualName = "Manually graded";

    /// <summary>A grade set by hand, as in the Result table: "10 · Manually graded", "Authentic · Manually graded".</summary>
    public static string ManualFull(Grade g) => $"{(g == Grade.Authentic ? "Authentic" : Label(g))} · {ManualName}";

    /// <summary>What the grade needs, in one line, as on the grading scale.</summary>
    public static string Meaning(Grade g) => g switch
    {
        Grade.Iconic => "Photo-matched in 3 or more match images, and unwashed.",
        Grade.Proven => "Photo-matched in 1 or 2 match images, and unwashed.",
        Grade.Matched => "Match worn and photo-matched, but has since been washed.",
        Grade.Issued => "Match issued or player issue: made for the player or a named game, not proven worn.",
        _ => "A genuine shirt, checked and confirmed, with no player or match link proven.",
    };

    /// <summary>Every grade from the top of the scale down.</summary>
    public static IReadOnlyList<Grade> Scale { get; } = [Grade.Iconic, Grade.Proven, Grade.Matched, Grade.Issued, Grade.Authentic];

    /// <summary>A grade saved under the old 1 to 10★ scale, as the nearest grade on this one (null for a fail, 1 to 3).</summary>
    public static Grade? FromStored(int value) => value switch
    {
        >= 11 => Grade.Iconic,
        10 => Grade.Proven,
        9 => Grade.Matched,
        >= 5 => Grade.Issued,
        4 => Grade.Authentic,
        _ => null,
    };

    /// <summary>A grade from its printed label ("10★", "10", "9", "8", "AUTHENTIC"), or null.</summary>
    public static Grade? FromLabel(string? label) => (label ?? "").Trim().ToUpperInvariant() switch
    {
        "10★" => Grade.Iconic,
        "10" => Grade.Proven,
        "9" => Grade.Matched,
        "8" => Grade.Issued,
        "AUTHENTIC" or "A" => Grade.Authentic,
        _ => null,
    };
}
