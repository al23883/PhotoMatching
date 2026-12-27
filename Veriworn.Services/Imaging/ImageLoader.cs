using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using SkiaSharp;
using Veriworn.Core.Models;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Storage;
using Veriworn.Services.Vision;

namespace Veriworn.Services.Imaging;

/// <summary>
/// Loads stored images (by their <see cref="StoredFile"/> id) and makes them fit the API's size limits while
/// keeping as much detail as possible.
/// </summary>
public class ImageLoader(IOptions<ClaudeOptions> options, IFileContentReader files)
{
    public static readonly string[] SupportedExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];

    public static bool IsSupported(string path) =>
        SupportedExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

    /// <summary>The largest photo file taken: well above any camera's, and small enough to hold in memory.</summary>
    public const long MaxFileBytes = 50 * 1024 * 1024;

    /// <summary>
    /// The most pixels opened (a 108-megapixel phone photo fits). A tiny file can claim to be enormous and use up the
    /// server's memory as it is decoded, so the size in its header is checked first.
    /// </summary>
    public const long MaxPixels = 120_000_000;

    public static string TooBig(string fileName) => $"{fileName} is too large. Please keep photos under {MaxFileBytes / 1024 / 1024} MB.";

    /// <summary>True for a real image of a size that is safe to open.</summary>
    public static bool IsPhoto(byte[] bytes) => SizeOf(bytes) is { } s && (long)s.Width * s.Height <= MaxPixels;

    private static bool IsTooLarge(SKCodec codec) => (long)codec.Info.Width * codec.Info.Height > MaxPixels;

    public static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    /// <summary>The stored file's bytes; throws <see cref="StoredFileMissingException"/> if it isn't there.</summary>
    public byte[] Read(int fileId) => files.Read(fileId) ?? throw new StoredFileMissingException(fileId);

    /// <summary>The image's media type, read from its bytes (JPEG when it can't be told).</summary>
    public static string MediaTypeOf(byte[] bytes)
    {
        using var codec = SKCodec.Create(new SKMemoryStream(bytes));
        return codec?.EncodedFormat switch
        {
            SKEncodedImageFormat.Png => "image/png",
            SKEncodedImageFormat.Webp => "image/webp",
            SKEncodedImageFormat.Gif => "image/gif",
            _ => "image/jpeg",
        };
    }

    public static string MediaTypeFor(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".gif" => "image/gif",
        _ => "image/jpeg",
    };

    /// <summary>
    /// Cuts out part of an image at full resolution ("zoom"). The box is [x, y, w, h] in thousandths of the image.
    /// Small crops are enlarged so their long edge is at least <paramref name="minLongEdge"/> pixels: the model looks
    /// at images in fixed-size patches, so enlarging a small region gives its fine detail (a tonal pattern, a crease,
    /// a stitch) many more patches to work with. It adds no information; it stops detail being averaged away.
    /// </summary>
    public PreparedImage Crop(int fileId, IReadOnlyList<int> box, int minLongEdge = 1400) =>
        Crop(Read(fileId), box, enhance: false, minLongEdge);

    public PreparedImage Crop(int fileId, IReadOnlyList<int> box, bool enhance, int minLongEdge = 1400, bool negative = false) =>
        Crop(Read(fileId), box, enhance, minLongEdge, negative);

    /// <param name="enhance">
    /// Return the pattern-enhanced version (see <see cref="EnhancePattern"/>) instead of the natural colours.
    /// </param>
    /// <param name="negative">With <paramref name="enhance"/>: invert, so the pattern prints as dark lines on light.</param>
    public PreparedImage Crop(byte[] bytes, IReadOnlyList<int> box, bool enhance, int minLongEdge = 1400, bool negative = false)
    {
        var (resized, scale) = CropBitmap(bytes, box, minLongEdge);
        using (resized)
        {
            using var output = enhance ? EnhancePattern(resized, scale, negative) : resized.Copy();
            using var image = SKImage.FromBitmap(output);
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, 93);
            return new PreparedImage(Convert.ToBase64String(data.ToArray()), "image/jpeg", output.Width, output.Height);
        }
    }

    /// <summary>
    /// Brings out a faint tonal fabric pattern. Converts to brightness, removes large-scale shading (folds, creases
    /// in a moving shirt, lighting) by subtracting a heavily blurred copy, lightly smooths away JPEG noise, then
    /// amplifies what is left - the fine lines of the pattern - to fill the grey range. Printed logos and lettering
    /// saturate to white/black, which keeps them as landmarks to measure the pattern against.
    /// </summary>
    internal static SKBitmap EnhancePattern(SKBitmap src, double upscale, bool negative = false)
    {
        int w = src.Width, h = src.Height, n = w * h;
        var pixels = src.Pixels;
        var lum = new float[n];
        for (var i = 0; i < n; i++)
        {
            var c = pixels[i];
            lum[i] = 0.299f * c.Red + 0.587f * c.Green + 0.114f * c.Blue;
        }

        // Radii are in output pixels; one source pixel is `upscale` output pixels wide.
        // Pattern lines are 1-2 source pixels wide; folds and creases in a moving shirt are much wider. Removing
        // everything broader than ~3.5 source pixels keeps the pattern and drops the folds.
        var noiseRadius = Math.Max(1, (int)Math.Round(upscale * 0.5));
        var shadingRadius = Math.Max(4, (int)Math.Round(upscale * 3.5));
        var fine = BoxBlur3(lum, w, h, noiseRadius);
        var shading = BoxBlur3(lum, w, h, shadingRadius);

        var detail = new float[n];
        for (var i = 0; i < n; i++) detail[i] = fine[i] - shading[i];

        // Robust spread (median absolute deviation) so big white logos don't swamp the gain.
        var sample = new float[Math.Min(n, 200_000)];
        var step = Math.Max(1, n / sample.Length);
        var count = 0;
        for (var i = 0; i < n && count < sample.Length; i += step) sample[count++] = Math.Abs(detail[i]);
        Array.Sort(sample, 0, count);
        var mad = Math.Max(0.25f, sample[count / 2]);
        var gain = 26f / (1.4826f * mad);

        var output = new SKBitmap(new SKImageInfo(w, h, SKColorType.Gray8));
        var bytes = new byte[n];
        for (var i = 0; i < n; i++) bytes[i] = (byte)Math.Clamp(128f + detail[i] * gain, 0f, 255f);
        if (negative)
            for (var i = 0; i < n; i++) bytes[i] = (byte)(255 - bytes[i]);
        System.Runtime.InteropServices.Marshal.Copy(bytes, 0, output.GetPixels(), n);
        return output;
    }

    /// <summary>Three passes of a separable box blur: a fast approximation of a Gaussian.</summary>
    private static float[] BoxBlur3(float[] input, int w, int h, int r)
    {
        var a = (float[])input.Clone();
        var b = new float[a.Length];
        for (var pass = 0; pass < 3; pass++)
        {
            BoxBlurH(a, b, w, h, r);
            BoxBlurV(b, a, w, h, r);
        }
        return a;
    }

    private static void BoxBlurH(float[] src, float[] dst, int w, int h, int r)
    {
        for (var y = 0; y < h; y++)
        {
            var row = y * w;
            float sum = 0;
            for (var x = -r; x <= r; x++) sum += src[row + Math.Clamp(x, 0, w - 1)];
            for (var x = 0; x < w; x++)
            {
                dst[row + x] = sum / (2 * r + 1);
                sum += src[row + Math.Min(x + r + 1, w - 1)] - src[row + Math.Max(x - r, 0)];
            }
        }
    }

    private static void BoxBlurV(float[] src, float[] dst, int w, int h, int r)
    {
        for (var x = 0; x < w; x++)
        {
            float sum = 0;
            for (var y = -r; y <= r; y++) sum += src[Math.Clamp(y, 0, h - 1) * w + x];
            for (var y = 0; y < h; y++)
            {
                dst[y * w + x] = sum / (2 * r + 1);
                sum += src[Math.Min(y + r + 1, h - 1) * w + x] - src[Math.Max(y - r, 0) * w + x];
            }
        }
    }

    /// <summary>
    /// Decodes an image the right way up. Phone photos are often stored sideways with an EXIF "orientation" tag that
    /// browsers obey; SkiaSharp ignores it, so without this the model would see (and draw boxes on) a sideways photo
    /// while people see it upright, and every box on it would land in the wrong place.
    /// </summary>
    public static SKBitmap DecodeUpright(byte[] bytes, out bool rotated)
    {
        using var codec = SKCodec.Create(new SKMemoryStream(bytes)) ?? throw new InvalidOperationException("Could not decode the image.");
        if (IsTooLarge(codec)) throw new InvalidOperationException("The image has too many pixels to open.");
        var origin = codec.EncodedOrigin;
        var bitmap = SKBitmap.Decode(codec) ?? throw new InvalidOperationException("Could not decode the image.");
        rotated = origin != SKEncodedOrigin.TopLeft;
        if (!rotated) return bitmap;
        using (bitmap) return ApplyOrigin(bitmap, origin);
    }

    /// <summary>
    /// A 64-bit picture fingerprint (difference hash): the photo shrunk to 9 x 8 grey pixels, one bit per pair of
    /// neighbours (is the left one brighter?). Photos that look nearly the same, such as a burst taken a second apart
    /// or the same photo saved at another size, differ in only a few bits; different scenes differ in about half.
    /// Decoded at a reduced size, so it is quick even for large photos. Null if the image can't be read.
    /// </summary>
    public static long? PictureHash(byte[] bytes)
    {
        using var codec = SKCodec.Create(new SKMemoryStream(bytes));
        if (codec is null || IsTooLarge(codec)) return null;
        var size = codec.GetScaledDimensions(1f / 8);
        using var bmp = new SKBitmap(new SKImageInfo(Math.Max(1, size.Width), Math.Max(1, size.Height)));
        if (codec.GetPixels(bmp.Info, bmp.GetPixels()) is not (SKCodecResult.Success or SKCodecResult.IncompleteInput)) return null;
        using var upright = codec.EncodedOrigin == SKEncodedOrigin.TopLeft ? bmp.Copy() : ApplyOrigin(bmp, codec.EncodedOrigin);
        return PictureHash(upright);
    }

    public static long PictureHash(SKBitmap bitmap)
    {
        using var tiny = bitmap.Resize(new SKImageInfo(9, 8), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        long hash = 0;
        for (var y = 0; y < 8; y++)
            for (var x = 0; x < 8; x++)
            {
                static double Grey(SKColor c) => 0.299 * c.Red + 0.587 * c.Green + 0.114 * c.Blue;
                if (Grey(tiny.GetPixel(x, y)) > Grey(tiny.GetPixel(x + 1, y))) hash |= 1L << (y * 8 + x);
            }
        return hash;
    }

    /// <summary>How many of the 64 bits two picture hashes differ in (0 = look the same).</summary>
    public static int HashDistance(long a, long b) => System.Numerics.BitOperations.PopCount((ulong)(a ^ b));

    /// <summary>
    /// Width / height of an image as people see it (upright), read from its header without decoding the pixels.
    /// Null if the image can't be read.
    /// </summary>
    public static double? AspectOf(byte[]? bytes) => SizeOf(bytes) is { } s ? (double)s.Width / s.Height : null;

    /// <summary>The upright width and height in pixels, read from the header. Null if the image can't be read.</summary>
    public static (int Width, int Height)? SizeOf(byte[]? bytes)
    {
        if (bytes is null) return null;
        using var codec = SKCodec.Create(new SKMemoryStream(bytes));
        if (codec is null || codec.Info.Height == 0) return null;
        var sideways = codec.EncodedOrigin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        return sideways ? (codec.Info.Height, codec.Info.Width) : (codec.Info.Width, codec.Info.Height);
    }

    /// <summary>The stored file's upright width / height, or null if it is missing or unreadable.</summary>
    public double? AspectOf(int fileId) => AspectOf(files.Read(fileId));

    /// <summary>The EXIF orientation of an image (1 = upright, 6 = stored rotated a quarter turn, ...).</summary>
    public static SKEncodedOrigin OriginOf(byte[] bytes)
    {
        using var codec = SKCodec.Create(new SKMemoryStream(bytes));
        return codec?.EncodedOrigin ?? SKEncodedOrigin.TopLeft;
    }

    private static SKBitmap ApplyOrigin(SKBitmap src, SKEncodedOrigin origin)
    {
        int w = src.Width, h = src.Height;
        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var dst = new SKBitmap(swap ? h : w, swap ? w : h, src.ColorType, src.AlphaType);
        using var canvas = new SKCanvas(dst);
        switch (origin)
        {
            case SKEncodedOrigin.TopRight: canvas.Translate(w, 0); canvas.Scale(-1, 1); break;                    // 2: mirrored
            case SKEncodedOrigin.BottomRight: canvas.Translate(w, h); canvas.RotateDegrees(180); break;           // 3: upside down
            case SKEncodedOrigin.BottomLeft: canvas.Translate(0, h); canvas.Scale(1, -1); break;                  // 4: flipped
            // 5: transposed, (x, y) -> (y, x)
            case SKEncodedOrigin.LeftTop: canvas.SetMatrix(new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1)); break;
            case SKEncodedOrigin.RightTop: canvas.Translate(h, 0); canvas.RotateDegrees(90); break;               // 6: quarter turn clockwise
            // 7: transverse, (x, y) -> (h - y, w - x)
            case SKEncodedOrigin.RightBottom: canvas.SetMatrix(new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1)); break;
            case SKEncodedOrigin.LeftBottom: canvas.Translate(0, w); canvas.RotateDegrees(270); break;            // 8: quarter turn anticlockwise
        }
        canvas.DrawBitmap(src, 0, 0);
        return dst;
    }

    /// <summary>
    /// Converts a box drawn on the sideways (as-stored) pixels of a photo to the same place on the upright photo.
    /// Used to repair boxes saved before images were decoded upright. Boxes are [x, y, w, h] in thousandths.
    /// </summary>
    public static int[] BoxToUpright(int[] b, SKEncodedOrigin origin) => origin switch
    {
        SKEncodedOrigin.RightTop => [1000 - (b[1] + b[3]), b[0], b[3], b[2]],
        SKEncodedOrigin.LeftBottom => [b[1], 1000 - (b[0] + b[2]), b[3], b[2]],
        SKEncodedOrigin.BottomRight => [1000 - (b[0] + b[2]), 1000 - (b[1] + b[3]), b[2], b[3]],
        _ => b,
    };

    /// <summary>
    /// The pixels a box in thousandths covers. Both edges are rounded to the nearest pixel (not truncated), so the crop
    /// is exactly the box people's circles are drawn against: truncating the left edge and the width separately put
    /// the right edge up to two pixels short, which shifts every circle drawn on a small close-up. At least 16 pixels
    /// each way (grown to the right and down, or left and up at the far edge) and always inside the image.
    /// </summary>
    internal static SKRectI PixelRect(IReadOnlyList<int> box, int width, int height)
    {
        static (int Start, int End) Span(int start, int size, int length)
        {
            var a = (int)Math.Round(Math.Clamp(start, 0, 1000) * (double)length / 1000, MidpointRounding.AwayFromZero);
            var b = (int)Math.Round(Math.Clamp(start + size, 0, 1000) * (double)length / 1000, MidpointRounding.AwayFromZero);
            a = Math.Clamp(a, 0, length - 1);
            b = Math.Clamp(b, a + 1, length);
            var min = Math.Min(16, length);
            if (b - a < min) { b = Math.Min(length, a + min); a = Math.Max(0, b - min); }
            return (a, b);
        }
        var (x0, x1) = Span(box[0], box[2], width);
        var (y0, y1) = Span(box[1], box[3], height);
        return new SKRectI(x0, y0, x1, y1);
    }

    /// <summary>
    /// The size in pixels a stored image is shown at: whole (as <see cref="Load"/>, at most <paramref name="maxEdge"/>) or,
    /// with a box, that crop of it (as <see cref="Crop(int, IReadOnlyList{int}, int)"/>). Null if it can't be read.
    /// </summary>
    public (int Width, int Height)? ShownSize(int fileId, IReadOnlyList<int>? box = null, int minLongEdge = 1400, int? maxEdge = null)
    {
        if (files.Read(fileId) is not { } bytes || SizeOf(bytes) is not { } full) return null;
        if (box is not null)
        {
            var rect = PixelRect(box, full.Width, full.Height);
            return CropSize(rect.Width, rect.Height, minLongEdge).Size;
        }
        var limit = maxEdge is > 0 ? Math.Min(options.Value.MaxImageEdge, maxEdge.Value) : options.Value.MaxImageEdge;
        var scale = Math.Min(1.0, (double)limit / Math.Max(full.Width, full.Height));
        return (Math.Max(1, (int)(full.Width * scale)), Math.Max(1, (int)(full.Height * scale)));
    }

    private ((int Width, int Height) Size, double Scale) CropSize(int w, int h, int minLongEdge)
    {
        var longest = Math.Max(w, h);
        var scale = longest < minLongEdge ? (double)minLongEdge / longest : 1.0;
        scale = Math.Min(scale, (double)options.Value.MaxImageEdge / longest);   // never past the size the API can use
        return Math.Abs(scale - 1.0) < 0.01 ? ((w, h), scale) : ((Math.Max(1, (int)(w * scale)), Math.Max(1, (int)(h * scale))), scale);
    }

    private (SKBitmap Bitmap, double Scale) CropBitmap(byte[] bytes, IReadOnlyList<int> box, int minLongEdge)
    {
        using var bitmap = DecodeUpright(bytes, out _);

        var rect = PixelRect(box, bitmap.Width, bitmap.Height);
        int w = rect.Width, h = rect.Height;

        using var cropped = new SKBitmap(w, h);
        bitmap.ExtractSubset(cropped, rect);   // always inside the photo (PixelRect)

        var (size, scale) = CropSize(w, h, minLongEdge);
        var info = new SKImageInfo(size.Width, size.Height);
        var resized = size == (w, h) ? cropped.Copy() : cropped.Resize(info, new SKSamplingOptions(SKCubicResampler.Mitchell));
        return (resized, scale);
    }

    /// <param name="maxEdge">
    /// Longest edge to send, for stages that don't need full detail (capped at <see cref="ClaudeOptions.MaxImageEdge"/>).
    /// Image tokens grow with pixel area, so halving the edge roughly quarters the cost of the image.
    /// </param>
    public PreparedImage Load(int fileId, int? maxEdge = null)
    {
        var opts = options.Value;
        var limit = maxEdge is > 0 ? Math.Min(opts.MaxImageEdge, maxEdge.Value) : opts.MaxImageEdge;
        var bytes = Read(fileId);
        using var bitmap = DecodeUpright(bytes, out var rotated);

        var longest = Math.Max(bitmap.Width, bitmap.Height);
        // A photo stored sideways is always re-encoded upright, so the model sees it the way people do.
        if (!rotated && bytes.Length <= opts.MaxImageBytes && longest <= limit)
            return new PreparedImage(Convert.ToBase64String(bytes), MediaTypeOf(bytes), bitmap.Width, bitmap.Height);

        // Re-encode as JPEG: shrink to the max edge, then step quality down until it fits.
        var scale = Math.Min(1.0, (double)limit / longest);
        var info = new SKImageInfo(Math.Max(1, (int)(bitmap.Width * scale)), Math.Max(1, (int)(bitmap.Height * scale)));
        using var resized = bitmap.Resize(info, new SKSamplingOptions(SKCubicResampler.Mitchell)) ?? bitmap;
        using var image = SKImage.FromBitmap(resized);

        byte[] jpeg = [];
        foreach (var quality in new[] { 92, 85, 75, 65 })
        {
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, quality);
            jpeg = data.ToArray();
            if (jpeg.Length <= opts.MaxImageBytes) break;
        }
        return new PreparedImage(Convert.ToBase64String(jpeg), "image/jpeg", info.Width, info.Height);
    }
}
