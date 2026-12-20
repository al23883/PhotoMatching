using SkiaSharp;
using Veriworn.Services.Imaging;
using static Veriworn.Services.Imaging.PhotoEdit;

namespace Veriworn.Tests;

public class PhotoEditTests
{
    [Fact]
    public void Cropping_moves_and_scales_a_box_with_the_photo()
    {
        // Keep the right half of the photo: a box at x 600 (of the whole) is at x 200 of the right half, twice as wide.
        var moved = MoveBox([600, 100, 100, 200], new Edit(0, 0.5, 0, 0.5, 1));
        Assert.Equal([200, 100, 200, 200], moved);
    }

    [Fact]
    public void A_detail_cut_out_of_the_photo_loses_its_box()
    {
        Assert.Null(MoveBox([100, 100, 100, 100], new Edit(0, 0.5, 0, 0.5, 1)));   // entirely in the left half
        Assert.Null(MoveBox([450, 100, 100, 100], new Edit(0, 0.52, 0, 0.48, 1))); // only 30% still visible
    }

    [Fact]
    public void A_detail_on_the_edge_is_clipped_to_what_is_still_visible()
    {
        // 70% of it stays in the right half.
        var moved = MoveBox([470, 100, 100, 100], new Edit(0, 0.5, 0, 0.5, 1));
        Assert.Equal([0, 100, 140, 100], moved);
    }

    [Fact]
    public void Quarter_turns_match_rotating_the_photo_itself()
    {
        // Paint a red square where the box is, rotate and crop the photo, and check the moved box is still red.
        using var bmp = new SKBitmap(1000, 600);
        using (var c = new SKCanvas(bmp))
        {
            c.Clear(SKColors.White);
            c.DrawRect(SKRect.Create(100, 60, 200, 120), new SKPaint { Color = SKColors.Red }); // box [100,100,200,200] in thousandths
        }
        var jpeg = SKImage.FromBitmap(bmp).Encode(SKEncodedImageFormat.Jpeg, 95).ToArray();
        var edit = new Edit(1, 0.1, 0.0, 0.8, 0.6); // one turn clockwise, then crop

        var outBytes = Apply(jpeg, edit);
        using var result = SKBitmap.Decode(outBytes);
        Assert.Equal((int)Math.Round(0.8 * 600), result.Width);  // turned photo is 600 wide, 1000 tall
        Assert.Equal((int)Math.Round(0.6 * 1000), result.Height);

        var box = MoveBox([100, 100, 200, 200], edit)!;
        var cx = (box[0] + box[2] / 2.0) / 1000 * result.Width;
        var cy = (box[1] + box[3] / 2.0) / 1000 * result.Height;
        var px = result.GetPixel((int)cx, (int)cy);
        Assert.True(px.Red > 200 && px.Green < 80, $"expected red at the moved box, got {px}");
    }

    [Fact]
    public void Four_turns_and_no_crop_change_nothing()
    {
        var edit = new Edit(4, 0, 0, 1, 1);
        Assert.True(edit.IsNoOp);
        Assert.Equal([123, 456, 78, 90], MoveBox([123, 456, 78, 90], edit));
        Assert.Equal("123,456,78,90", MoveBox("123,456,78,90", edit));
        Assert.Null(MoveBox((string?)null, edit));
    }
}
