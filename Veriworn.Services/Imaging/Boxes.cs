namespace Veriworn.Services.Imaging;

/// <summary>
/// Feature locations are boxes [x, y, width, height] in thousandths of the image's width and height (0-1000),
/// so they hold whatever size the image is displayed at. Stored as "x,y,w,h".
///
/// A box that runs outside 0-1000 is rejected rather than clamped: it almost always means the model answered in
/// pixels, and squashing pixel values into range puts the highlight in the wrong place. No box beats a wrong box.
/// </summary>
public static class Boxes
{
    private const int Tolerance = 10;   // allow a hair over the edge for features touching the border

    /// <summary>True if the box is the right shape and lies within the image (in thousandths).</summary>
    public static bool InRange(IReadOnlyList<int>? box) =>
        box is { Count: 4 } && box[0] >= -Tolerance && box[1] >= -Tolerance && box[2] > 0 && box[3] > 0
        && box[0] + box[2] <= 1000 + Tolerance && box[1] + box[3] <= 1000 + Tolerance;

    /// <summary>
    /// True when a set of boxes from one answer looks like it was given in pixels (any box out of range).
    /// The in-range ones are then probably pixels too: they are converted when the picture's size is known
    /// (<see cref="ViewMap.InThousandths"/>), otherwise dropped.
    /// </summary>
    public static bool LooksLikePixels(IEnumerable<IReadOnlyList<int>?> boxes) =>
        boxes.Any(b => b is { Count: 4 } && !InRange(b));

    /// <summary>
    /// A box in pixels of a picture this size, in thousandths of it. A box hanging over the edge is cut off there; null
    /// when it isn't a box or none of it is on the picture.
    /// </summary>
    public static List<int>? FromPixels(IReadOnlyList<int>? box, int width, int height)
    {
        if (box is not { Count: 4 } || box[2] <= 0 || box[3] <= 0 || width <= 0 || height <= 0) return null;
        static int At(int v, int size) => (int)Math.Round(Math.Clamp(v, 0, size) * 1000.0 / size);
        int x0 = At(box[0], width), y0 = At(box[1], height), x1 = At(box[0] + box[2], width), y1 = At(box[1] + box[3], height);
        return x1 > x0 && y1 > y0 ? [x0, y0, x1 - x0, y1 - y0] : null;
    }

    /// <summary>Validates a model-supplied box; null if it isn't a usable box in thousandths.</summary>
    public static string? Format(IReadOnlyList<int>? box)
    {
        if (!InRange(box)) return null;
        var x = Math.Clamp(box![0], 0, 999);
        var y = Math.Clamp(box[1], 0, 999);
        var w = Math.Min(box[2], 1000 - x);
        var h = Math.Min(box[3], 1000 - y);
        if (w < 5 || h < 5) return null;            // degenerate: not worth drawing
        if (w > 950 && h > 950) return null;        // "the whole image" isn't a location
        return $"{x},{y},{w},{h}";
    }

    /// <summary>
    /// True when the box's centre lies within <paramref name="area"/> grown by <paramref name="margin"/> of its size on
    /// every side. Used to drop a feature box that lands off the player's shirt (another player, the crowd): the scan's
    /// shirt box is approximate, hence the margin.
    /// </summary>
    public static bool CentreNear(IReadOnlyList<int> box, IReadOnlyList<int> area, double margin = 0.25)
    {
        double cx = box[0] + box[2] / 2.0, cy = box[1] + box[3] / 2.0;
        double mx = area[2] * margin, my = area[3] * margin;
        return cx >= area[0] - mx && cx <= area[0] + area[2] + mx && cy >= area[1] - my && cy <= area[1] + area[3] + my;
    }

    /// <summary>
    /// A box in thousandths of a picture cut from a photo (<paramref name="area"/>, thousandths of the photo), as
    /// thousandths of the whole photo. Both edges are rounded. Null when the box is missing or out of range.
    /// </summary>
    public static List<int>? ToPhoto(IReadOnlyList<int>? box, IReadOnlyList<int> area)
    {
        if (box is not { Count: 4 } b || !InRange(b)) return null;
        static int Map(int v, int start, int size) =>
            (int)Math.Round(start + Math.Clamp(v, 0, 1000) * size / 1000.0, MidpointRounding.AwayFromZero);
        int x0 = Map(b[0], area[0], area[2]), y0 = Map(b[1], area[1], area[3]);
        int x1 = Map(b[0] + b[2], area[0], area[2]), y1 = Map(b[1] + b[3], area[1], area[3]);
        return [x0, y0, Math.Max(1, x1 - x0), Math.Max(1, y1 - y0)];
    }

    public static int[]? Parse(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var parts = s.Split(',');
        if (parts.Length != 4) return null;
        var v = new int[4];
        for (var i = 0; i < 4; i++)
            if (!int.TryParse(parts[i], out v[i])) return null;
        return v;
    }

    /// <summary>
    /// Part of a crop (in thousandths of the crop) as a box on the whole photo. It never reaches outside the crop: null
    /// when the part itself doesn't lie inside it.
    /// </summary>
    public static int[]? PartOf(int[] crop, int[] part)
    {
        if (crop.Length != 4 || part.Length != 4 || part.Any(v => v is < 0 or > 1000) || part[2] < 1 || part[3] < 1
            || part[0] + part[2] > 1000 || part[1] + part[3] > 1000) return null;
        int At(int start, int size, int p) => start + (int)Math.Round(p * size / 1000.0);
        int x0 = At(crop[0], crop[2], part[0]), y0 = At(crop[1], crop[3], part[1]);
        int x1 = At(crop[0], crop[2], part[0] + part[2]), y1 = At(crop[1], crop[3], part[1] + part[3]);
        return [x0, y0, Math.Max(1, x1 - x0), Math.Max(1, y1 - y0)];
    }
}
