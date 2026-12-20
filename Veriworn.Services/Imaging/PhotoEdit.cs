using SkiaSharp;

namespace Veriworn.Services.Imaging;

/// <summary>
/// Rotating and cropping a reference photo that's already been analysed, while keeping everything that points at a
/// place on it (detail boxes, landmark boxes) pointing at the same place on the edited photo.
///
/// Boxes are [x, y, w, h] in thousandths of the upright photo. An edit is a number of clockwise quarter turns,
/// applied first, then a crop given as fractions (0–1) of the turned photo.
/// </summary>
public static class PhotoEdit
{
    /// <summary>A detail that's mostly cut off (less than this share still visible) loses its box.</summary>
    public const double MinVisibleShare = 0.5;

    public sealed record Edit(int QuarterTurns, double X, double Y, double W, double H)
    {
        public int Turns => ((QuarterTurns % 4) + 4) % 4;
        public bool IsValid => W > 0.01 && H > 0.01 && X >= -0.001 && Y >= -0.001 && X + W <= 1.001 && Y + H <= 1.001;
        public bool IsNoOp => Turns == 0 && X <= 0.001 && Y <= 0.001 && W >= 0.999 && H >= 0.999;
    }

    /// <summary>Where a box ends up after the edit, or null if the detail is (mostly) cut out of the photo.</summary>
    public static int[]? MoveBox(int[] box, Edit edit)
    {
        double x = box[0], y = box[1], w = box[2], h = box[3];
        // Each clockwise quarter turn: what was at (x, y) moves to (1000 - y - h, x), and width and height swap.
        for (var i = 0; i < edit.Turns; i++) (x, y, w, h) = (1000 - (y + h), x, h, w);

        // Crop: keep the part of the box inside the crop, then measure it against the crop.
        double cx = edit.X * 1000, cy = edit.Y * 1000, cw = edit.W * 1000, ch = edit.H * 1000;
        double x1 = Math.Max(x, cx), y1 = Math.Max(y, cy), x2 = Math.Min(x + w, cx + cw), y2 = Math.Min(y + h, cy + ch);
        if (x2 <= x1 || y2 <= y1) return null;
        if ((x2 - x1) * (y2 - y1) < MinVisibleShare * w * h) return null;

        var nx = (int)Math.Round((x1 - cx) / cw * 1000);
        var ny = (int)Math.Round((y1 - cy) / ch * 1000);
        var nw = (int)Math.Round((x2 - x1) / cw * 1000);
        var nh = (int)Math.Round((y2 - y1) / ch * 1000);
        nx = Math.Clamp(nx, 0, 999); ny = Math.Clamp(ny, 0, 999);
        nw = Math.Clamp(nw, 1, 1000 - nx); nh = Math.Clamp(nh, 1, 1000 - ny);
        return [nx, ny, nw, nh];
    }

    /// <summary>The same, for a box stored as text ("x,y,w,h"). Null in, null out.</summary>
    public static string? MoveBox(string? box, Edit edit) =>
        Boxes.Parse(box) is { } b && MoveBox(b, edit) is { } moved ? string.Join(",", moved) : null;

    /// <summary>Applies the edit to the photo itself (upright first), returning a high-quality JPEG.</summary>
    public static byte[] Apply(byte[] photo, Edit edit)
    {
        using var upright = ImageLoader.DecodeUpright(photo, out _);
        var turned = upright;
        for (var i = 0; i < edit.Turns; i++)
        {
            var next = new SKBitmap(turned.Height, turned.Width);
            using (var c = new SKCanvas(next))
            {
                c.Translate(next.Width, 0);
                c.RotateDegrees(90);
                c.DrawBitmap(turned, 0, 0);
            }
            if (!ReferenceEquals(turned, upright)) turned.Dispose();
            turned = next;
        }
        try
        {
            var px = (int)Math.Round(edit.X * turned.Width);
            var py = (int)Math.Round(edit.Y * turned.Height);
            var pw = Math.Clamp((int)Math.Round(edit.W * turned.Width), 1, turned.Width - px);
            var ph = Math.Clamp((int)Math.Round(edit.H * turned.Height), 1, turned.Height - py);
            using var cropped = new SKBitmap(pw, ph);
            using (var c = new SKCanvas(cropped))
                c.DrawBitmap(turned, SKRect.Create(px, py, pw, ph), SKRect.Create(0, 0, pw, ph));
            using var image = SKImage.FromBitmap(cropped);
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, 93);
            return data.ToArray();
        }
        finally
        {
            if (!ReferenceEquals(turned, upright)) turned.Dispose();
        }
    }
}
