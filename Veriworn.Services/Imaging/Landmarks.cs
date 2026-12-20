using System.Text.Json;

namespace Veriworn.Services.Imaging;

/// <summary>
/// Where the fixed printed elements (manufacturer logo, crest, sponsor) are on a photo, as boxes in thousandths.
/// The tonal fabric pattern is compared against these, so each comparison gets paired close-ups of the same
/// landmark area on the reference shirt and on the match shirt.
/// </summary>
public sealed record LandmarkSet(int? ImageId, string? Logo, string? Crest, string? Sponsor)
{
    public static LandmarkSet? From(int? imageId, IReadOnlyList<int>? logo, IReadOnlyList<int>? crest, IReadOnlyList<int>? sponsor,
        IReadOnlyList<int>? shirtBox = null)
    {
        // An answer in pixels anywhere means none of these boxes can be trusted.
        if (Boxes.LooksLikePixels([logo, crest, sponsor])) return null;
        var set = new LandmarkSet(imageId, Boxes.Format(logo), Boxes.Format(crest), Boxes.Format(sponsor));
        if (set.Logo is null && set.Crest is null && set.Sponsor is null) return null;
        return Plausible(set, shirtBox) ? set : null;
    }

    /// <summary>
    /// Rejects landmark boxes that can't be right on a front view: each must sit inside the shirt (when we know
    /// where the shirt is), the logo and crest side by side at chest height, the sponsor below them, and none of
    /// them bigger than the shirt itself. Misplaced boxes would produce close-ups of a face or the shorts, which
    /// is worse than no close-up.
    /// </summary>
    internal static bool Plausible(LandmarkSet set, IReadOnlyList<int>? shirtBox)
    {
        var logo = Boxes.Parse(set.Logo); var crest = Boxes.Parse(set.Crest); var sponsor = Boxes.Parse(set.Sponsor);
        static (double X, double Y) Centre(int[] b) => (b[0] + b[2] / 2.0, b[1] + b[3] / 2.0);

        if (shirtBox is { Count: 4 } s && Boxes.InRange(s))
        {
            // Allow a margin: the scan's shirt box is approximate too.
            double mx = s[2] * 0.15, my = s[3] * 0.15;
            foreach (var b in new[] { logo, crest, sponsor })
            {
                if (b is null) continue;
                var (cx, cy) = Centre(b);
                if (cx < s[0] - mx || cx > s[0] + s[2] + mx || cy < s[1] - my || cy > s[1] + s[3] + my) return false;
                if (b[2] > s[2] * 1.2 || b[3] > s[3] * 1.2) return false;
            }
        }
        if (logo is not null && crest is not null)
        {
            var (lx, ly) = Centre(logo); var (cx, cy) = Centre(crest);
            var height = Math.Max(logo[3], crest[3]);
            if (Math.Abs(ly - cy) > height * 2.5) return false;   // not side by side
        }
        if (sponsor is not null)
        {
            var (_, sy) = Centre(sponsor);
            foreach (var b in new[] { logo, crest })
                if (b is not null && Centre(b).Y > sy) return false;   // a chest logo can't be below the sponsor
        }
        return true;
    }

    public string ToJson() => JsonSerializer.Serialize(this);

    public static LandmarkSet? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<LandmarkSet>(json); }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// The areas worth comparing, keyed by landmark: the region around the logo and the crest, and the band above
    /// and across the top of the sponsor - where the pattern meets the fixed elements.
    /// </summary>
    public IReadOnlyList<(string Key, string Label, int[] Region)> Regions()
    {
        var list = new List<(string, string, int[])>();
        if (Boxes.Parse(Logo) is { } logo) list.Add(("logo", "around the manufacturer logo", Around(logo, 1.1)));
        if (Boxes.Parse(Crest) is { } crest) list.Add(("crest", "around the crest", Around(crest, 0.9)));
        if (Boxes.Parse(Sponsor) is { } s)
            list.Add(("sponsor", "above and across the top of the sponsor",
                Clamp(s[0] - s[2] / 10, s[1] - s[3] * 9 / 10, s[2] * 12 / 10, s[3] * 13 / 10)));
        return list;
    }

    /// <summary>Grows a box by <paramref name="factor"/> of its own size on every side.</summary>
    private static int[] Around(int[] b, double factor)
    {
        var mx = (int)(Math.Max(b[2], b[3]) * factor);
        return Clamp(b[0] - mx, b[1] - mx, b[2] + 2 * mx, b[3] + 2 * mx);
    }

    private static int[] Clamp(int x, int y, int w, int h)
    {
        var x0 = Math.Clamp(x, 0, 990); var y0 = Math.Clamp(y, 0, 990);
        var x1 = Math.Clamp(x + w, x0 + 10, 1000); var y1 = Math.Clamp(y + h, y0 + 10, 1000);
        return [x0, y0, x1 - x0, y1 - y0];
    }
}
