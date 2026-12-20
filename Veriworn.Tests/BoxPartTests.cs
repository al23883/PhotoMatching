using Veriworn.Services.Imaging;

namespace Veriworn.Tests;

/// <summary>The public verify page may only ask for pieces of a crop that was issued.</summary>
public class BoxPartTests
{
    [Fact]
    public void A_part_of_a_crop_lands_inside_it_on_the_photo() =>
        Assert.Equal([300, 450, 100, 125], Boxes.PartOf([200, 400, 400, 500], [250, 100, 250, 250]));

    [Fact]
    public void The_whole_crop_is_itself() =>
        Assert.Equal([200, 400, 400, 500], Boxes.PartOf([200, 400, 400, 500], [0, 0, 1000, 1000]));

    [Theory]
    [InlineData(-1, 0, 100, 100)]
    [InlineData(950, 0, 100, 100)]
    [InlineData(0, 950, 100, 100)]
    [InlineData(0, 0, 0, 100)]
    [InlineData(int.MaxValue, 0, int.MaxValue, 100)]
    public void A_part_reaching_outside_the_crop_is_refused(int x, int y, int w, int h) =>
        Assert.Null(Boxes.PartOf([200, 400, 400, 500], [x, y, w, h]));
}
