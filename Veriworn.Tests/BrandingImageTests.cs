using SkiaSharp;
using Veriworn.Services.Imaging;

namespace Veriworn.Tests;

public class BrandingImageTests
{
    // A "photo of a signature": off-white paper with a dark ink stroke in the middle.
    private static byte[] SignatureOnPaper(int w = 400, int h = 200)
    {
        using var bmp = new SKBitmap(w, h);
        using (var c = new SKCanvas(bmp))
        {
            c.Clear(new SKColor(245, 243, 238));
            using var ink = new SKPaint { Color = new SKColor(20, 20, 40), StrokeWidth = 6, IsAntialias = true, Style = SKPaintStyle.Stroke };
            c.DrawLine(120, 100, 280, 110, ink);
        }
        using var img = SKImage.FromBitmap(bmp);
        return img.Encode(SKEncodedImageFormat.Jpeg, 92).ToArray();
    }

    [Fact]
    public void Paper_becomes_transparent_and_the_ink_is_kept_and_trimmed()
    {
        var (png, error) = BrandingImage.Prepare(SignatureOnPaper(), 1400, removeBackground: true);
        Assert.Null(error);
        using var bmp = SKBitmap.Decode(png);
        // Trimmed down to the stroke (plus a little padding), not the whole 400×200 sheet.
        Assert.InRange(bmp.Width, 160, 200);
        Assert.InRange(bmp.Height, 10, 40);
        Assert.Equal(0, bmp.GetPixel(0, 0).Alpha);                      // corner: paper, now transparent
        Assert.Equal(255, bmp.GetPixel(bmp.Width / 2, bmp.Height / 2).Alpha); // middle: ink, still solid
    }

    [Fact]
    public void Without_background_removal_the_image_is_kept_whole()
    {
        var (png, error) = BrandingImage.Prepare(SignatureOnPaper(), 1400, removeBackground: false);
        Assert.Null(error);
        using var bmp = SKBitmap.Decode(png);
        Assert.Equal(400, bmp.Width);
        Assert.Equal(255, bmp.GetPixel(0, 0).Alpha);
    }

    [Fact]
    public void Large_images_are_shrunk()
    {
        var (png, _) = BrandingImage.Prepare(SignatureOnPaper(3000, 1500), 1200, removeBackground: false);
        using var bmp = SKBitmap.Decode(png);
        Assert.Equal(1200, bmp.Width);
    }

    [Fact]
    public void A_blank_sheet_or_a_non_image_is_refused_with_a_helpful_message()
    {
        using var blank = new SKBitmap(200, 100);
        using (var c = new SKCanvas(blank)) c.Clear(SKColors.White);
        using var img = SKImage.FromBitmap(blank);
        var (png, error) = BrandingImage.Prepare(img.Encode(SKEncodedImageFormat.Png, 100).ToArray(), 1400, removeBackground: true);
        Assert.Null(png);
        Assert.Contains("couldn't find a signature", error);

        var (none, error2) = BrandingImage.Prepare("not an image"u8.ToArray(), 1400, removeBackground: false);
        Assert.Null(none);
        Assert.Contains("isn't an image", error2);
    }
}
