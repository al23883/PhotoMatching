using Wornprint.Core.Matching;

namespace Wornprint.Core.Grading;

public static class Grades
{
    public static string Label(Grade g) => g == Grade.G10Star ? "10★" : ((int)g).ToString();

    /// <summary>Passed = 4 to 10★. Not passed = 1 to 3.</summary>
    public static bool Passed(Grade g) => g >= Grade.G4;

    /// <param name="photos">For grade 9: the confirmed match photos it rests on, named instead of the scale's "1–2".</param>
    public static string Name(Grade g, int? photos = null) => g switch
    {
        Grade.G9 when photos > 0 => $"Photo-matched, {photos} photo{(photos == 1 ? "" : "s")}",
        Grade.G10Star => "Photo-matched, unwashed",
        Grade.G10 => "Photo-matched",
        Grade.G9 => "Photo-matched, 1–2 photos",
        Grade.G8 => "Match worn, unwashed",
        Grade.G7 => "Match worn, washed",
        Grade.G6 => "Match issued",
        Grade.G5 => "Player spec",
        Grade.G4 => "Authentic, unconfirmed use",
        Grade.G3 => "Inconsistencies found",
        Grade.G2 => "Major inconsistencies",
        _ => "Not genuine",
    };
}
