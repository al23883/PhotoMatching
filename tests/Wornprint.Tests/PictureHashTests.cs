using Wornprint.Core.Domain;
using Wornprint.Core.Matching;

namespace Wornprint.Tests;

/// <summary>Spotting burst shots (near-identical photos of the same moment) by picture hash.</summary>
public class PictureHashTests
{
    [Fact]
    public void Picture_hash_sees_a_resaved_photo_as_the_same_and_another_scene_as_different()
    {
        using var scene = new SkiaSharp.SKBitmap(640, 480);
        using (var c = new SkiaSharp.SKCanvas(scene))
        {
            c.Clear(SkiaSharp.SKColors.DarkGreen);
            using var p = new SkiaSharp.SKPaint { Color = SkiaSharp.SKColors.Red };
            c.DrawRect(250, 120, 120, 220, p);
        }
        using var brighter = new SkiaSharp.SKBitmap(640, 480);
        using (var c = new SkiaSharp.SKCanvas(brighter))
        using (var p = new SkiaSharp.SKPaint { ColorFilter = SkiaSharp.SKColorFilter.CreateLighting(SkiaSharp.SKColors.White, new SkiaSharp.SKColor(20, 20, 20)) })
            c.DrawBitmap(scene, 0, 0, p);
        using var other = new SkiaSharp.SKBitmap(640, 480);
        using (var c = new SkiaSharp.SKCanvas(other))
        {
            c.Clear(SkiaSharp.SKColors.DarkGreen);
            using var p = new SkiaSharp.SKPaint { Color = SkiaSharp.SKColors.Red };
            c.DrawRect(40, 300, 300, 120, p);
        }
        var h = Wornprint.Core.Vision.ImageLoader.PictureHash(scene);
        Assert.True(Wornprint.Core.Vision.ImageLoader.HashDistance(h, Wornprint.Core.Vision.ImageLoader.PictureHash(brighter)) <= GameScorer.BurstDistance);
        Assert.True(Wornprint.Core.Vision.ImageLoader.HashDistance(h, Wornprint.Core.Vision.ImageLoader.PictureHash(other)) > GameScorer.BurstDistance);
    }
}
