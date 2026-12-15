using SkiaSharp;
using Wornprint.Core.Vision;

namespace Wornprint.Tests;

/// <summary>Phone photos stored sideways (EXIF orientation) must be read upright, and old boxes converted.</summary>
public class ImageOrientationTests
{
    [Fact]
    public void Quarter_turn_box_moves_to_the_upright_position()
    {
        // Feature #202 (crest vs the final C of CMC) was boxed on the sideways pixels of a phone photo.
        // On the upright photo the same area is the right-hand chest, not the Castore logo on the left.
        var upright = ImageLoader.BoxToUpright([210, 210, 240, 190], SKEncodedOrigin.RightTop);
        Assert.Equal(new[] { 600, 210, 190, 240 }, upright);
    }

    [Fact]
    public void Other_turns_and_upright_photos()
    {
        Assert.Equal(new[] { 210, 550, 190, 240 }, ImageLoader.BoxToUpright([210, 210, 240, 190], SKEncodedOrigin.LeftBottom));
        Assert.Equal(new[] { 550, 600, 240, 190 }, ImageLoader.BoxToUpright([210, 210, 240, 190], SKEncodedOrigin.BottomRight));
        Assert.Equal(new[] { 210, 210, 240, 190 }, ImageLoader.BoxToUpright([210, 210, 240, 190], SKEncodedOrigin.TopLeft));
    }

    [Fact]
    public void Sideways_phone_photo_decodes_upright()
    {
        // A real iPhone photo stored landscape with "rotate 90" (only on the machine that has it).
        const string path = @"C:\Projects\Wornprint\src\Wornprint.Api\App_Data\shirts\8\80600efee58c43b9b35c1d041c47309b.jpeg";
        if (!File.Exists(path)) return;
        Assert.Equal(SKEncodedOrigin.RightTop, ImageLoader.OriginOf(File.ReadAllBytes(path)));
        using var raw = SKBitmap.Decode(path);
        using var upright = ImageLoader.DecodeUpright(File.ReadAllBytes(path), out var rotated);
        Assert.True(rotated);
        Assert.True(raw.Width > raw.Height, "stored sideways");
        Assert.True(upright.Height > upright.Width, "shown upright, as in a browser");
        Assert.Equal(raw.Width, upright.Height);
    }
}
