using SkiaSharp;
using Wornprint.Core.Domain;
using Wornprint.Core.Vision;

namespace Wornprint.Tests;

/// <summary>The reference photo check: size, sharpness, lighting and missing views.</summary>
public class PhotoQualityTests
{
    /// <summary>A fine checkerboard (lots of crisp detail), optionally blurred, at a given grey level.</summary>
    private static SKBitmap Board(int w, int h, byte dark = 60, byte light = 200, float blur = 0)
    {
        var bmp = new SKBitmap(w, h);
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(new SKColor(light, light, light));
            using var paint = new SKPaint { Color = new SKColor(dark, dark, dark) };
            for (var y = 0; y < h; y += 6)
                for (var x = (y / 6) % 2 * 6; x < w; x += 12)
                    canvas.DrawRect(x, y, 6, 6, paint);
        }
        if (blur <= 0) return bmp;
        var blurred = new SKBitmap(w, h);
        using (var canvas = new SKCanvas(blurred))
        using (var paint = new SKPaint { ImageFilter = SKImageFilter.CreateBlur(blur, blur) })
            canvas.DrawBitmap(bmp, 0, 0, paint);
        bmp.Dispose();
        return blurred;
    }

    [Fact]
    public void A_sharp_well_lit_large_photo_passes()
    {
        using var bmp = Board(1600, 1200);
        Assert.Empty(PhotoQuality.Check(bmp).Problems);
    }

    [Fact]
    public void A_blurred_photo_is_flagged()
    {
        using var bmp = Board(1600, 1200, blur: 12);
        var c = PhotoQuality.Check(bmp);
        Assert.True(c.Sharpness < PhotoQuality.MinSharpness, $"sharpness {c.Sharpness}");
        Assert.Contains(c.Problems, p => p.Contains("blurred"));
    }

    [Fact]
    public void A_sharp_shirt_on_a_plain_background_is_not_called_blurred()
    {
        // Detail only in the middle third, plain grey everywhere else: like a flat-laid shirt on a table.
        using var bmp = new SKBitmap(1600, 1200);
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(new SKColor(150, 150, 150));
            using var board = Board(530, 400);
            canvas.DrawBitmap(board, 535, 400);
        }
        Assert.DoesNotContain(PhotoQuality.Check(bmp).Problems, p => p.Contains("blurred"));
    }

    [Fact]
    public void A_small_photo_is_flagged()
    {
        using var bmp = Board(800, 600);
        Assert.Contains(PhotoQuality.Check(bmp).Problems, p => p.Contains("Small photo"));
    }

    [Fact]
    public void A_very_dark_photo_is_flagged()
    {
        using var bmp = Board(1600, 1200, dark: 5, light: 40);
        Assert.Contains(PhotoQuality.Check(bmp).Problems, p => p.Contains("Very dark"));
    }

    [Fact]
    public void Missing_views_are_listed_and_a_full_set_needs_nothing()
    {
        var missing = PhotoQuality.MissingViews([ShirtView.Back]);
        Assert.Contains(missing, m => m.StartsWith("A front photo"));
        Assert.Contains(missing, m => m.StartsWith("A side photo"));
        Assert.DoesNotContain(missing, m => m.StartsWith("A back photo"));
        Assert.Empty(PhotoQuality.MissingViews([ShirtView.Front, ShirtView.Back, ShirtView.Left, ShirtView.Detail]));
    }
}
