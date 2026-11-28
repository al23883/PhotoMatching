using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;
using Wornprint.Data.Services;

namespace Wornprint.Tests;

/// <summary>Scoring, candidate-selection and token-saving rules added in the accuracy/cost review.</summary>
public class AccuracyChangesTests
{
    private static int _id = 5000;
    private static ShirtFeature F(int d, Permanence p = Permanence.Permanent) =>
        new() { Id = ++_id, Distinctiveness = d, Permanence = p, Category = FeatureCategory.PatternAlignment };
    private static ScoredFinding S(ShirtFeature f, FindingResult r, string c = "High") => new(f, r, c, "obs");

    [Fact]
    public void Low_certainty_agreements_alone_cannot_make_a_probable_match()
    {
        // Before: two Low agreements on distinctiveness-5 features scored exactly 50 and were called a probable match.
        var r = EvidenceScorer.Score([S(F(5), FindingResult.Consistent, "Low"), S(F(5), FindingResult.Consistent, "Low")], true);
        Assert.Equal(50, r.Score);
        Assert.Equal(MatchVerdict.Inconclusive, r.Verdict);
        Assert.Contains("0 distinctive permanent feature(s) agree", r.Explanation);
    }

    [Fact]
    public void Low_certainty_agreement_still_adds_support()
    {
        var a = S(F(5), FindingResult.Consistent, "Medium");
        var without = EvidenceScorer.Score([a], true);
        var with = EvidenceScorer.Score([a, S(F(4), FindingResult.Consistent, "Low")], true);
        Assert.True(with.Score > without.Score);
        Assert.Equal(1.6, with.Weights[1], 2);   // 4 x 0.4
    }

    [Fact]
    public void Low_certainty_third_agreement_does_not_complete_a_match()
    {
        var strong = new[] { S(F(5), FindingResult.Consistent), S(F(5), FindingResult.Consistent) };
        var withLow = EvidenceScorer.Score([.. strong, S(F(5), FindingResult.Consistent, "Low")], true);
        var withMedium = EvidenceScorer.Score([.. strong, S(F(5), FindingResult.Consistent, "Medium")], true);
        Assert.Equal(MatchVerdict.ProbableMatch, withLow.Verdict);
        Assert.Equal(MatchVerdict.Match, withMedium.Verdict);
    }

    [Fact]
    public void Low_sightings_of_the_same_detail_in_two_photos_of_a_game_count_together()
    {
        // Each photo alone has only low-certainty agreements; two independent Low sightings pool to Medium.
        var a = F(5); var b = F(5);
        GamePhoto P() => new(0, MatchVerdict.Inconclusive, ReviewStatus.Unreviewed,
            [S(a, FindingResult.Consistent, "Low"), S(b, FindingResult.Consistent, "Low")]);
        Assert.Equal(MatchVerdict.Inconclusive, EvidenceScorer.Score(P().Findings, true).Verdict);
        var game = GameScorer.Score("G", [P(), P()]);
        Assert.Equal(MatchVerdict.ProbableMatch, game.Verdict);
    }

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
        var path = Path.Combine(Path.GetTempPath(), $"wp-load-{Guid.NewGuid():N}.jpg");
        using (var bmp = new SkiaSharp.SKBitmap(2400, 1600))
        {
            using var canvas = new SkiaSharp.SKCanvas(bmp);
            canvas.Clear(SkiaSharp.SKColors.Red);
            using var img = SkiaSharp.SKImage.FromBitmap(bmp);
            using var data = img.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 90);
            File.WriteAllBytes(path, data.ToArray());
        }
        try
        {
            var loader = new ImageLoader(Microsoft.Extensions.Options.Options.Create(new Wornprint.Core.ClaudeOptions()));
            Assert.Equal(2400, loader.Load(path).Width);              // default: untouched
            var small = loader.Load(path, 1200);
            Assert.Equal((1200, 800), (small.Width, small.Height));     // shrunk, aspect kept
            Assert.Equal(2400, loader.Load(path, 9999).Width);          // never enlarged past MaxImageEdge
        }
        finally { File.Delete(path); }
    }
}
