using SkiaSharp;

namespace Veriworn.Tests.Support;

/// <summary>Small real pictures to upload.</summary>
public static class TestPhoto
{
    public static byte[] Jpeg(int width = 400, int height = 300, byte shade = 90) => Encode(width, height, shade, SKEncodedImageFormat.Jpeg);

    public static byte[] Png(int width = 400, int height = 300, byte shade = 90) => Encode(width, height, shade, SKEncodedImageFormat.Png);

    /// <summary>Stripes and a blob, so sharpness and the picture hash have something to see.</summary>
    private static byte[] Encode(int width, int height, byte shade, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(new SKColor(shade, 120, 200));
            using var ink = new SKPaint { Color = SKColors.White };
            for (var x = shade % 13; x < width; x += 26) canvas.DrawRect(x, 0, 9, height, ink);
            ink.Color = SKColors.DarkRed;
            canvas.DrawCircle(width * (shade / 255f), height / 2f, height / 5f, ink);
        }
        using var data = bitmap.Encode(format, 92);
        return data.ToArray();
    }
}
