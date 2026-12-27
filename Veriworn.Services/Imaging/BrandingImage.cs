using SkiaSharp;

namespace Veriworn.Services.Imaging;

/// <summary>Cleans up images people upload for their documents: logos and signatures.</summary>
public static class BrandingImage
{
    /// <summary>
    /// Decodes any common image (PNG, JPEG, WebP, …), shrinks it to a sensible size, optionally turns a photographed
    /// or scanned signature's paper background transparent, trims empty margins, and re-encodes it as PNG.
    /// Re-encoding also means only clean image data is ever stored and served back.
    /// </summary>
    public static (byte[]? Png, string? Error) Prepare(byte[] bytes, int maxEdge, bool removeBackground)
    {
        const string notAnImage = "That file isn't an image we can read. Please use a PNG, JPEG or WebP.";
        // SkiaSharp throws (rather than returning null) for data it has no decoder for, so check first.
        using var codec = bytes.Length == 0 ? null : SKCodec.Create(new SKMemoryStream(bytes));
        if (codec is null) return (null, notAnImage);
        if (!ImageLoader.IsPhoto(bytes)) return (null, "That image has too many pixels. Please use a smaller one.");
        if (SKBitmap.Decode(codec) is not { } check) return (null, notAnImage);
        check.Dispose();
        // Upright, as people see it: phone photos are often stored sideways with an EXIF orientation tag.
        using var decoded = ImageLoader.DecodeUpright(bytes, out _);
        if (decoded is null) return (null, notAnImage);

        var scale = Math.Min(1.0, (double)maxEdge / Math.Max(decoded.Width, decoded.Height));
        var info = new SKImageInfo(Math.Max(1, (int)(decoded.Width * scale)), Math.Max(1, (int)(decoded.Height * scale)), SKColorType.Rgba8888, SKAlphaType.Unpremul);
        using var bmp = decoded.Resize(info, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)) ?? decoded.Copy(SKColorType.Rgba8888);

        if (removeBackground)
        {
            // Ink stays, paper goes: pixels fade out as they get lighter, so pen strokes keep soft, natural edges.
            for (var y = 0; y < bmp.Height; y++)
            for (var x = 0; x < bmp.Width; x++)
            {
                var c = bmp.GetPixel(x, y);
                var lum = 0.299 * c.Red + 0.587 * c.Green + 0.114 * c.Blue;
                var a = lum >= 205 ? 0 : lum <= 120 ? 255 : (int)(255 * (205 - lum) / 85);
                bmp.SetPixel(x, y, c.WithAlpha((byte)Math.Min(c.Alpha, a)));
            }
        }

        // Trim transparent margins so the signature sits neatly on the line.
        int minX = bmp.Width, minY = bmp.Height, maxX = -1, maxY = -1;
        for (var y = 0; y < bmp.Height; y++)
        for (var x = 0; x < bmp.Width; x++)
            if (bmp.GetPixel(x, y).Alpha > 16) { minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
        if (maxX < 0) return (null, removeBackground
            ? "We couldn't find a signature in that image. Try a darker pen on plain white paper, or untick “Remove the paper background”."
            : "That image is empty.");

        var pad = 8;
        var rect = SKRectI.Create(Math.Max(0, minX - pad), Math.Max(0, minY - pad),
            Math.Min(bmp.Width, maxX + pad + 1) - Math.Max(0, minX - pad), Math.Min(bmp.Height, maxY + pad + 1) - Math.Max(0, minY - pad));
        using var cropped = new SKBitmap(rect.Width, rect.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        if (!bmp.ExtractSubset(cropped, rect)) return (null, "That image couldn't be processed.");
        using var image = SKImage.FromBitmap(cropped);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return (data.ToArray(), null);
    }
}
