using SkiaSharp;
using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

/// <summary>One reference photo's measurements and anything worth fixing about it.</summary>
public sealed record PhotoCheck(int LongEdge, double Sharpness, double Brightness, IReadOnlyList<string> Problems);

/// <summary>
/// Checks reference photos of a shirt before they are studied, so a weak fingerprint isn't built from them.
/// Everything here is measured in code (no AI cost):
///   - size: the long edge in pixels. Fine pattern and lettering flaws need detail; under ~1,200 px they blur away.
///   - sharpness: how much fine edge detail survives (the spread of a Laplacian filter over a fixed-size greyscale
///     copy, so photos of different sizes compare fairly). A soft, out-of-focus or shaken photo scores low.
///   - brightness: the average grey level, 0-255. Very dark photos hide the tonal pattern; washed-out ones lose it.
/// Thresholds are deliberately forgiving: they flag photos that will clearly hurt matching, not ones that are merely
/// not perfect.
/// </summary>
public static class PhotoQuality
{
    public const int MinLongEdge = 1200;
    public const double MinSharpness = 100;   // sharp phone and camera photos measure ~450-12,000; clearly soft ones far less
    public const double MinBrightness = 45, MaxBrightness = 225;
    private const int Probe = 800;   // long edge of the copy the measurements are taken on

    public static PhotoCheck Check(string path)
    {
        using var bitmap = ImageLoader.DecodeUpright(File.ReadAllBytes(path), out _);
        return Check(bitmap);
    }

    public static PhotoCheck Check(SKBitmap bitmap)
    {
        var longEdge = Math.Max(bitmap.Width, bitmap.Height);
        var scale = Math.Min(1.0, (double)Probe / longEdge);
        int w = Math.Max(1, (int)(bitmap.Width * scale)), h = Math.Max(1, (int)(bitmap.Height * scale));
        using var small = scale < 1 ? bitmap.Resize(new SKImageInfo(w, h), new SKSamplingOptions(SKFilterMode.Linear)) : bitmap.Copy();

        var lum = new double[w * h];
        double total = 0;
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var c = small.GetPixel(x, y);
                var v = 0.299 * c.Red + 0.587 * c.Green + 0.114 * c.Blue;
                lum[y * w + x] = v;
                total += v;
            }
        var brightness = total / lum.Length;

        // Variance of the 4-neighbour Laplacian (high where there are crisp edges and fine texture), measured in an
        // 8 x 8 grid of tiles. The score is a busy tile's (the 85th percentile), not the whole photo's average: a sharp
        // shirt on a plain background has large flat areas that would otherwise make it look blurred.
        const int grid = 8;
        var tiles = new List<double>();
        for (var ty = 0; ty < grid; ty++)
            for (var tx = 0; tx < grid; tx++)
            {
                int x0 = Math.Max(1, tx * w / grid), x1 = Math.Min(w - 1, (tx + 1) * w / grid);
                int y0 = Math.Max(1, ty * h / grid), y1 = Math.Min(h - 1, (ty + 1) * h / grid);
                double sum = 0, sumSq = 0;
                var n = 0;
                for (var y = y0; y < y1; y++)
                    for (var x = x0; x < x1; x++)
                    {
                        var i = y * w + x;
                        var lap = lum[i - 1] + lum[i + 1] + lum[i - w] + lum[i + w] - 4 * lum[i];
                        sum += lap; sumSq += lap * lap; n++;
                    }
                if (n > 0) tiles.Add(sumSq / n - Math.Pow(sum / n, 2));
            }
        tiles.Sort();
        var sharpness = tiles.Count == 0 ? 0 : tiles[(int)(tiles.Count * 0.85)];

        var problems = new List<string>();
        if (longEdge < MinLongEdge)
            problems.Add($"Small photo ({longEdge} px on its long side): fine detail such as the fabric pattern may not show. Aim for {MinLongEdge} px or more.");
        if (sharpness < MinSharpness)
            problems.Add("Looks blurred or out of focus: retake it with the camera steady and focused on the shirt.");
        if (brightness < MinBrightness)
            problems.Add("Very dark: the faint fabric pattern won't show. Retake it in brighter, even light.");
        else if (brightness > MaxBrightness)
            problems.Add("Very bright or washed out: retake it without direct sunlight or flash glare.");
        return new PhotoCheck(longEdge, Math.Round(sharpness, 1), Math.Round(brightness, 1), problems);
    }

    /// <summary>Views worth adding: front and back are needed; at least one side view and a close-up help.</summary>
    public static IReadOnlyList<string> MissingViews(IEnumerable<ShirtView> views)
    {
        var have = views.ToHashSet();
        var missing = new List<string>();
        if (!have.Contains(ShirtView.Front)) missing.Add("A front photo: most match photos show the front, so it matters most.");
        if (!have.Contains(ShirtView.Back)) missing.Add("A back photo: the name and number are checked against it.");
        if (!have.Contains(ShirtView.Left) && !have.Contains(ShirtView.Right)) missing.Add("A side photo: players are often photographed side-on.");
        if (!have.Overlaps([ShirtView.Detail, ShirtView.ClubBadge, ShirtView.ManufacturerLogo, ShirtView.Sponsor])) missing.Add("Close-ups of the sponsor, crest and maker's logo: the fabric pattern around them is the strongest evidence.");
        return missing;
    }
}
