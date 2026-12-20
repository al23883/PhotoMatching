using Veriworn.Claude;
using Veriworn.Core.Models;
using Veriworn.Services.Imaging;
using Veriworn.Services.Investigations;
using Veriworn.Services.Storage;
using Veriworn.Services.Vision;

namespace Veriworn.Tests;

/// <summary>Candidate-selection and token-saving rules added in the accuracy/cost review.</summary>
public class AccuracyChangesTests
{
    [Fact]
    public void Target_kit_players_take_the_candidate_slots_before_possibles()
    {
        var ctx = new MatchContext("", "", "", "", "", "");
        var scan = new ScanResult("Good", ctx,
        [
            new("a", "kit", "", "", "Front", 5, "Possibly", "NotVisible"),
            new("b", "kit", "", "", "Front", 5, "Possibly", "NotVisible"),
            new("c", "kit", "", "", "Front", 5, "Possibly", "NotVisible"),
            new("d", "kit", "", "", "Front", 3, "Yes", "NotVisible"),
        ]);
        var rows = InvestigationRunner.ToSightings(1, new SourceImage { Id = 3 }, scan);
        Assert.True(rows.Single(r => r.PositionInFrame == "d").IsCandidate);
        Assert.Equal(3, rows.Count(r => r.IsCandidate));
    }

    [Theory]
    [InlineData("natural", true, false)]
    [InlineData("enhanced", false, true)]
    [InlineData("both", true, true)]
    [InlineData(null, true, true)]
    [InlineData("weird", true, true)]
    public void Zoom_returns_only_the_view_asked_for(string? view, bool natural, bool enhanced) =>
        Assert.Equal((natural, enhanced), ClaudeVisionClient.ZoomViews(view));

    [Fact]
    public void An_unset_option_leaves_a_key_unchanged()
    {
        Assert.Equal(InvestigationRunner.Key("a", "b"), InvestigationRunner.Key("a", "b", ""));
        Assert.NotEqual(InvestigationRunner.Key("a", "b"), InvestigationRunner.Key("a", "b", "edge 1568"));
    }

    [Fact]
    public void Whole_photo_can_be_sent_smaller_for_a_stage()
    {
        var files = new InMemoryFiles();
        using (var bmp = new SkiaSharp.SKBitmap(2400, 1600))
        {
            using var canvas = new SkiaSharp.SKCanvas(bmp);
            canvas.Clear(SkiaSharp.SKColors.Red);
            using var img = SkiaSharp.SKImage.FromBitmap(bmp);
            using var data = img.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 90);
            files[1] = data.ToArray();
        }
        var loader = new ImageLoader(Microsoft.Extensions.Options.Options.Create(new ClaudeOptions()), files);
        Assert.Equal(2400, loader.Load(1).Width);              // default: untouched
        var small = loader.Load(1, 1200);
        Assert.Equal((1200, 800), (small.Width, small.Height));     // shrunk, aspect kept
        Assert.Equal(2400, loader.Load(1, 9999).Width);          // never enlarged past MaxImageEdge
        Assert.Equal("image/jpeg", loader.Load(1).MediaType);
        Assert.Throws<StoredFileMissingException>(() => loader.Load(2));   // not in the database
    }
}
