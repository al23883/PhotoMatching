using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;
using Wornprint.Data.Services;

namespace Wornprint.Tests;

public class ScoringTests
{
    private static int _id;
    private static ShirtFeature F(Permanence p, int d) => new() { Id = ++_id, Permanence = p, Distinctiveness = d, Category = FeatureCategory.NamePlacement };
    private static ScoredFinding S(ShirtFeature f, FindingResult r, string c = "High") => new(f, r, c, "obs");

    [Fact]
    public void Several_distinctive_permanent_agreements_is_a_match()
    {
        var findings = new[]
        {
            S(F(Permanence.Permanent, 5), FindingResult.Consistent),
            S(F(Permanence.Permanent, 4), FindingResult.Consistent),
            S(F(Permanence.Permanent, 4), FindingResult.Consistent, "Medium"),
            S(F(Permanence.Permanent, 2), FindingResult.Consistent),
            S(F(Permanence.MatchSpecific, 3), FindingResult.NotVisible),
        };
        var r = EvidenceScorer.Score(findings, sightingConfirmed: true);
        Assert.Equal(MatchVerdict.Match, r.Verdict);
        Assert.True(r.Score >= 75);
    }

    [Fact]
    public void Clear_contradiction_on_distinctive_permanent_feature_excludes_despite_agreements()
    {
        var findings = new[]
        {
            S(F(Permanence.Permanent, 5), FindingResult.Consistent),
            S(F(Permanence.Permanent, 5), FindingResult.Consistent),
            S(F(Permanence.Permanent, 4), FindingResult.Consistent),
            S(F(Permanence.Permanent, 5), FindingResult.Inconsistent, "Medium"),
        };
        var r = EvidenceScorer.Score(findings, true);
        Assert.Equal(MatchVerdict.NotMatch, r.Verdict);
        Assert.Contains("Excluded by permanent feature", r.Explanation);
    }

    [Fact]
    public void Low_certainty_contradiction_does_not_exclude_outright()
    {
        var findings = new[]
        {
            S(F(Permanence.Permanent, 5), FindingResult.Consistent),
            S(F(Permanence.Permanent, 5), FindingResult.Consistent),
            S(F(Permanence.Permanent, 4), FindingResult.Consistent),
            S(F(Permanence.Permanent, 4), FindingResult.Inconsistent, "Low"),
        };
        var r = EvidenceScorer.Score(findings, true);
        Assert.NotEqual(MatchVerdict.NotMatch, r.Verdict);
    }

    [Fact]
    public void Low_certainty_disagreement_is_not_counted_but_is_flagged()
    {
        var agree = new[]
        {
            S(F(Permanence.Permanent, 5), FindingResult.Consistent, "Medium"),
            S(F(Permanence.Permanent, 3), FindingResult.Consistent, "Medium"),
        };
        var borderline = S(F(Permanence.Permanent, 4), FindingResult.Inconsistent, "Low");
        var without = EvidenceScorer.Score(agree, true);
        var with = EvidenceScorer.Score(agree.Append(borderline).ToArray(), true);
        Assert.Equal(without.Score, with.Score);
        Assert.Equal(without.Verdict, with.Verdict);
        Assert.Equal(0, with.Weights.Last());
        Assert.Contains($"Unresolved", with.Explanation);
        Assert.Contains($"#{borderline.Feature.Id}", with.Explanation);
    }

    [Fact]
    public void Unresolved_distinctive_disagreement_caps_verdict_at_probable()
    {
        var strong = new[]
        {
            S(F(Permanence.Permanent, 5), FindingResult.Consistent),
            S(F(Permanence.Permanent, 4), FindingResult.Consistent),
            S(F(Permanence.Permanent, 4), FindingResult.Consistent, "Medium"),
            S(F(Permanence.Permanent, 2), FindingResult.Consistent),
        };
        Assert.Equal(MatchVerdict.Match, EvidenceScorer.Score(strong, true).Verdict);
        var withDoubt = strong.Append(S(F(Permanence.Permanent, 4), FindingResult.Inconsistent, "Low")).ToArray();
        Assert.Equal(MatchVerdict.ProbableMatch, EvidenceScorer.Score(withDoubt, true).Verdict);
    }

    [Fact]
    public void Medium_certainty_disagreement_on_distinctive_permanent_feature_still_excludes()
    {
        var findings = new[]
        {
            S(F(Permanence.Permanent, 5), FindingResult.Consistent),
            S(F(Permanence.Permanent, 4), FindingResult.Inconsistent, "Medium"),
        };
        Assert.Equal(MatchVerdict.NotMatch, EvidenceScorer.Score(findings, true).Verdict);
    }

    [Fact]
    public void Reused_comparison_is_rescored_with_current_rules()
    {
        var a = F(Permanence.Permanent, 5);
        var b = F(Permanence.Permanent, 3);
        var c = F(Permanence.Permanent, 4);
        var features = new Dictionary<int, ShirtFeature> { [a.Id] = a, [b.Id] = b, [c.Id] = c };
        var old = new Sighting
        {
            Comparison = new Comparison
            {
                Verdict = MatchVerdict.Inconclusive, Score = 43, SightingConfirmed = true,
                Findings =
                [
                    new FeatureFinding { ShirtFeatureId = a.Id, Result = FindingResult.Consistent, Certainty = "Medium" },
                    new FeatureFinding { ShirtFeatureId = b.Id, Result = FindingResult.Consistent, Certainty = "Medium" },
                    new FeatureFinding { ShirtFeatureId = c.Id, Result = FindingResult.Inconsistent, Certainty = "Low", Weight = -3.2 },
                ],
            },
        };
        var copy = InvestigationRunner.CloneSighting(old, 2, 12, withComparison: true, features);
        Assert.Equal(MatchVerdict.ProbableMatch, copy.Comparison!.Verdict);
        Assert.Equal(0, copy.Comparison.Findings.Single(f => f.ShirtFeatureId == c.Id).Weight);
    }

    [Fact]
    public void Different_mud_is_not_held_against_the_shirt()
    {
        var perm = new[]
        {
            S(F(Permanence.Permanent, 5), FindingResult.Consistent),
            S(F(Permanence.Permanent, 4), FindingResult.Consistent),
            S(F(Permanence.Permanent, 4), FindingResult.Consistent),
        };
        var withMud = perm.Append(S(F(Permanence.MatchSpecific, 5), FindingResult.Inconsistent)).ToArray();
        Assert.Equal(EvidenceScorer.Score(perm, true).Score, EvidenceScorer.Score(withMud, true).Score);
    }

    [Fact]
    public void Nothing_visible_is_inconclusive()
    {
        var findings = new[] { S(F(Permanence.Permanent, 5), FindingResult.NotVisible), S(F(Permanence.Permanent, 1), FindingResult.Consistent) };
        var r = EvidenceScorer.Score(findings, true);
        Assert.Equal(MatchVerdict.Inconclusive, r.Verdict);
    }

    [Fact]
    public void Unconfirmed_sighting_is_not_a_match()
    {
        var findings = new[] { S(F(Permanence.Permanent, 5), FindingResult.Consistent), S(F(Permanence.Permanent, 5), FindingResult.Consistent) };
        Assert.Equal(MatchVerdict.NotMatch, EvidenceScorer.Score(findings, false).Verdict);
    }

    [Fact]
    public void Different_sleeve_length_excludes_even_with_agreeing_features()
    {
        var findings = new[] { S(F(Permanence.Permanent, 5), FindingResult.Consistent), S(F(Permanence.Permanent, 5), FindingResult.Consistent) };
        Assert.Equal(MatchVerdict.NotMatch, EvidenceScorer.Score(findings, true, sleeveLengthMismatch: true).Verdict);
    }

    [Theory]
    [InlineData("Short", "Long", true)]
    [InlineData("Long", "Short", true)]
    [InlineData("Short", "Short", false)]
    [InlineData("Long", "Long", false)]
    [InlineData("Short", "Unknown", false)]
    [InlineData("Unknown", "Long", false)]
    [InlineData(null, "Short", false)]
    [InlineData("Long", "ShortWithBaseLayer", true)]
    [InlineData("Short", "ShortWithBaseLayer", false)]
    [InlineData("ShortWithBaseLayer", "Long", true)]
    [InlineData("Long", "Unknown", false)]
    [InlineData("Long", "rubbish", false)]
    public void Sleeve_mismatch_only_when_both_known_and_opposite(string? reference, string? observed, bool mismatch) =>
        Assert.Equal(mismatch, EvidenceScorer.SleeveLengthMismatch(reference, observed));

    [Fact]
    public void BuildComparison_uses_the_shirts_recorded_sleeve_over_the_models_reading()
    {
        var a = F(Permanence.Permanent, 5);
        var features = new Dictionary<int, ShirtFeature> { [a.Id] = a };
        var result = new CompareResult("Yes", "Short", "ShortWithBaseLayer", "", [new(a.Id, "Consistent", "High", "seen")], [], "", "High");
        var c = InvestigationRunner.BuildComparison(1, result, features, shirtSleeve: "Long");
        Assert.Equal(MatchVerdict.NotMatch, c.Verdict);
        Assert.Equal("Long", c.ReferenceSleeveLength);
        Assert.Equal("ShortWithBaseLayer", c.ObservedSleeveLength);
    }

    [Fact]
    public void Short_sleeve_over_a_base_layer_is_not_excluded_for_a_short_sleeved_shirt()
    {
        var a = F(Permanence.Permanent, 5);
        var features = new Dictionary<int, ShirtFeature> { [a.Id] = a };
        var result = new CompareResult("Yes", "Short", "ShortWithBaseLayer", "", [new(a.Id, "Consistent", "High", "seen")], [], "", "High");
        var c = InvestigationRunner.BuildComparison(1, result, features, shirtSleeve: "Short");
        Assert.NotEqual(MatchVerdict.NotMatch, c.Verdict);
    }

    [Fact]
    public void Scan_does_not_drop_a_long_reading_for_a_short_sleeved_shirt()
    {
        // A matching base layer easily reads as a long sleeve at scan resolution, so "Long" against a short-sleeved
        // target goes on to the detailed comparison instead of being ruled out.
        var ctx = new MatchContext("", "", "", "", "", "");
        var scan = new ScanResult("Good", ctx,
        [
            new("left", "red home", "", "", "Front", 5, "Yes", "NotVisible", SleeveLength: "Long"),
            new("centre", "red home", "", "", "Front", 4, "Yes", "NotVisible", SleeveLength: "ShortWithBaseLayer"),
            new("right", "red home", "", "", "Front", 3, "Possibly", "NotVisible", SleeveLength: "Unknown"),
        ]);
        var rows = InvestigationRunner.ToSightings(1, new SourceImage { Id = 7 }, scan, shirtSleeve: "Short");
        Assert.All(rows, r => Assert.True(r.IsCandidate));
        Assert.Equal("Long", rows.Single(r => r.PositionInFrame == "left").SleeveLength);
        Assert.Equal(0, InvestigationRunner.SleeveRuledOut(rows, "Short"));
    }

    [Theory]
    [InlineData("Short", "Long", false)]
    [InlineData("Long", "Short", true)]
    [InlineData("Long", "ShortWithBaseLayer", true)]
    [InlineData("Short", "ShortWithBaseLayer", false)]
    [InlineData("Long", "Unknown", false)]
    [InlineData(null, "Long", false)]
    public void Scan_rules_out_only_on_a_reliable_sleeve_reading(string? shirt, string? observed, bool rulesOut) =>
        Assert.Equal(rulesOut, Sleeves.ScanRulesOut(shirt, observed));

    [Fact]
    public void Scan_drops_short_sleeves_with_a_base_layer_for_a_long_sleeved_shirt()
    {
        var ctx = new MatchContext("", "", "", "", "", "");
        var scan = new ScanResult("Good", ctx,
        [
            new("left", "red home", "14", "HENRY", "Front", 5, "Yes", "Yes", SleeveLength: "ShortWithBaseLayer"),
            new("right", "red home", "", "", "Front", 4, "Yes", "NotVisible", SleeveLength: "Long"),
        ]);
        var rows = InvestigationRunner.ToSightings(1, new SourceImage { Id = 7 }, scan, shirtSleeve: "Long");
        Assert.Equal("right", rows.Single(r => r.IsCandidate).PositionInFrame);
    }

    [Fact]
    public void Scan_keeps_everyone_when_the_shirts_sleeve_is_not_known()
    {
        var ctx = new MatchContext("", "", "", "", "", "");
        var scan = new ScanResult("Good", ctx, [new("left", "red home", "14", "HENRY", "Front", 5, "Yes", "Yes", SleeveLength: "Long")]);
        var rows = InvestigationRunner.ToSightings(1, new SourceImage { Id = 7 }, scan);
        Assert.True(rows.Single().IsCandidate);
        Assert.Equal(0, InvestigationRunner.SleeveRuledOut(rows, null));
    }

    [Fact]
    public void BuildComparison_excludes_on_sleeve_mismatch_and_records_both_lengths()
    {
        var a = F(Permanence.Permanent, 5);
        var features = new Dictionary<int, ShirtFeature> { [a.Id] = a };
        var result = new CompareResult("Yes", "Short", "Long", "", [new(a.Id, "Consistent", "High", "seen")], [], "", "High");
        var c = InvestigationRunner.BuildComparison(1, result, features);
        Assert.Equal(MatchVerdict.NotMatch, c.Verdict);
        Assert.Equal("Short", c.ReferenceSleeveLength);
        Assert.Equal("Long", c.ObservedSleeveLength);
    }

    [Fact]
    public void Missing_and_unknown_feature_numbers_are_handled()
    {
        var a = F(Permanence.Permanent, 5);
        var b = F(Permanence.Permanent, 3);
        var features = new Dictionary<int, ShirtFeature> { [a.Id] = a, [b.Id] = b };
        var result = new CompareResult("Yes", "Unknown", "Unknown", "", [new(a.Id, "Consistent", "High", "seen"), new(999, "Consistent", "High", "bogus")], [], "", "High");
        var c = InvestigationRunner.BuildComparison(1, result, features);
        Assert.Equal(2, c.Findings.Count);
        Assert.Equal(FindingResult.NotVisible, c.Findings.Single(f => f.ShirtFeatureId == b.Id).Result);
    }

    [Fact]
    public void Identified_player_is_the_only_candidate()
    {
        var ctx = new MatchContext("", "", "", "", "", "");
        var scan = new ScanResult("Good", ctx,
        [
            new("left", "red home", "", "", "Front", 4, "Yes", "NotVisible"),
            new("centre", "red home", "14", "HENRY", "Back", 5, "Yes", "Yes"),
            new("right", "blue away", "4", "", "Back", 5, "No", "No"),
        ]);
        var rows = InvestigationRunner.ToSightings(1, new SourceImage { Id = 7 }, scan);
        Assert.Single(rows, r => r.IsCandidate);
        Assert.Equal("centre", rows.Single(r => r.IsCandidate).PositionInFrame);
    }

    [Fact]
    public void Unidentified_players_in_plausible_kit_are_candidates_up_to_three()
    {
        var ctx = new MatchContext("", "", "", "", "", "");
        var scan = new ScanResult("Good", ctx, Enumerable.Range(1, 5)
            .Select(i => new ScanSighting($"p{i}", "red home", "", "", "Front", i, "Possibly", "NotVisible")).ToList());
        var rows = InvestigationRunner.ToSightings(1, new SourceImage { Id = 7 }, scan);
        Assert.Equal(3, rows.Count(r => r.IsCandidate));
        Assert.DoesNotContain(rows, r => r.IsCandidate && r.Visibility < 3);
    }

    [Fact]
    public void Reused_sighting_copies_comparison_and_review_only_when_allowed()
    {
        var old = new Sighting
        {
            Id = 5, RunId = 1, SourceImageId = 9, PositionInFrame = "centre", IsCandidate = true, Visibility = 5,
            Comparison = new Comparison
            {
                Id = 3, SightingId = 5, Verdict = MatchVerdict.ProbableMatch, Score = 71, Review = ReviewStatus.Confirmed,
                Findings = [new FeatureFinding { Id = 8, ShirtFeatureId = 4, Result = FindingResult.Consistent, Weight = 4 }],
            },
        };
        var withCmp = InvestigationRunner.CloneSighting(old, runId: 2, sourceImageId: 12, withComparison: true);
        Assert.Equal((2, 12, 0), (withCmp.RunId, withCmp.SourceImageId, withCmp.Id));
        Assert.Equal(71, withCmp.Comparison!.Score);
        Assert.Equal(ReviewStatus.Confirmed, withCmp.Comparison.Review);
        Assert.Equal(0, withCmp.Comparison.Id);
        Assert.Equal(0, withCmp.Comparison.Findings.Single().Id);
        Assert.Null(InvestigationRunner.CloneSighting(old, 2, 12, withComparison: false).Comparison);
    }

    [Fact]
    public void Excluded_games_are_read_from_the_report_builder()
    {
        Assert.Equal(["Wolves (2026-11-01)", "Spurs"],
            InvestigationRunner.ExcludedGames("""{"version":1,"excludedGames":["Wolves (2026-11-01)","Spurs",""]}"""));
        Assert.Empty(InvestigationRunner.ExcludedGames(null));
        Assert.Empty(InvestigationRunner.ExcludedGames("""{"version":1}"""));      // older builder: nothing excluded
        Assert.Empty(InvestigationRunner.ExcludedGames("null"));                   // no builder saved
        Assert.Empty(InvestigationRunner.ExcludedGames("not json"));
    }

    [Fact]
    public void Boxes_are_validated_and_clamped()
    {
        Assert.Equal("100,200,300,400", Boxes.Format([100, 200, 300, 400]));
        Assert.Equal("995,0,5,50", Boxes.Format([995, -5, 8, 50]));       // a hair over the edge is trimmed
        Assert.Null(Boxes.Format([900, -20, 400, 50]));                   // well outside: rejected, not squashed
        Assert.Null(Boxes.Format([1200, 800, 300, 400]));                 // pixels, not thousandths
        Assert.Null(Boxes.Format([1, 2, 3]));                             // wrong shape
        Assert.Null(Boxes.Format([]));                                    // NotVisible
        Assert.Null(Boxes.Format([10, 10, 2, 2]));                        // too small to draw
        Assert.Null(Boxes.Format([0, 0, 1000, 1000]));                    // whole image is not a location
        Assert.Equal([100, 200, 300, 400], Boxes.Parse("100,200,300,400"));
        Assert.Null(Boxes.Parse("junk"));
    }

    [Fact]
    public void Comparison_keeps_match_boxes_only_for_checked_features()
    {
        var a = F(Permanence.Permanent, 5);
        var b = F(Permanence.Permanent, 3);
        var features = new Dictionary<int, ShirtFeature> { [a.Id] = a, [b.Id] = b };
        var result = new CompareResult("Yes", "Unknown", "Unknown", "", [
            new(a.Id, "Consistent", "High", "seen", [400, 300, 120, 90]),
            new(b.Id, "NotVisible", "Low", "hidden", [10, 10, 50, 50]),
        ], [], "", "High");
        var c = InvestigationRunner.BuildComparison(1, result, features);
        Assert.Equal("400,300,120,90", c.Findings.Single(f => f.ShirtFeatureId == a.Id).MatchBox);
        Assert.Null(c.Findings.Single(f => f.ShirtFeatureId == b.Id).MatchBox);
    }

    [Fact]
    public void Pixel_coordinates_anywhere_in_an_answer_drop_all_its_boxes()
    {
        // Regression: photo 11 came back in pixels; one box happened to be in range after clamping and was wrong.
        var a = F(Permanence.Permanent, 5);
        var b = F(Permanence.Permanent, 3);
        var features = new Dictionary<int, ShirtFeature> { [a.Id] = a, [b.Id] = b };
        var result = new CompareResult("Yes", "Unknown", "Unknown", "", [
            new(a.Id, "Consistent", "High", "seen", [1240, 610, 180, 160]),
            new(b.Id, "Consistent", "High", "seen", [840, 770, 400, 500]),
        ], [], "", "High");
        var c = InvestigationRunner.BuildComparison(1, result, features);
        Assert.All(c.Findings, f => Assert.Null(f.MatchBox));
    }

    [Fact]
    public void Shirt_box_from_scan_is_kept_and_expanded_for_the_close_up()
    {
        var ctx = new MatchContext("", "", "", "", "", "");
        var scan = new ScanResult("Good", ctx, [new("centre", "blue home", "37", "", "Front", 5, "Yes", "Yes", [300, 200, 250, 350])]);
        var row = InvestigationRunner.ToSightings(1, new SourceImage { Id = 18 }, scan).Single();
        Assert.Equal("300,200,250,350", row.ShirtBox);
        Assert.Equal([240, 140, 370, 470], InvestigationRunner.Expand([300, 200, 250, 350], 60));
        Assert.Equal([0, 0, 160, 1000], InvestigationRunner.Expand([10, 10, 100, 980], 50));   // stays inside the image
    }

    [Fact]
    public void Crop_returns_full_resolution_enlarged_region()
    {
        var path = Path.Combine(Path.GetTempPath(), $"wp-crop-{Guid.NewGuid():N}.png");
        using (var bmp = new SkiaSharp.SKBitmap(2000, 1000))
        {
            using var canvas = new SkiaSharp.SKCanvas(bmp);
            canvas.Clear(SkiaSharp.SKColors.Blue);
            using var img = SkiaSharp.SKImage.FromBitmap(bmp);
            using var data = img.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
            File.WriteAllBytes(path, data.ToArray());
        }
        try
        {
            var loader = new ImageLoader(Microsoft.Extensions.Options.Options.Create(new Wornprint.Core.ClaudeOptions()));
            var crop = loader.Crop(path, [100, 100, 100, 200]);   // 200x200 px region
            Assert.Equal(1400, Math.Max(crop.Width, crop.Height));   // enlarged so detail isn't averaged away
            Assert.Equal(crop.Width, crop.Height);                    // aspect ratio kept
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Pattern_enhancement_brings_out_a_faint_line_under_broad_shading()
    {
        // Blue fabric with a broad dark "fold" across it and a pattern line only 3 levels lighter than the blue.
        using var bmp = new SkiaSharp.SKBitmap(400, 400);
        for (var y = 0; y < 400; y++)
        for (var x = 0; x < 400; x++)
        {
            var fold = (int)(25 * Math.Exp(-Math.Pow((x - 250) / 60.0, 2)));   // wide shading, much stronger than the line
            var line = x is 100 or 101 ? 3 : 0;                                // faint 2px pattern line
            bmp.SetPixel(x, y, new SkiaSharp.SKColor(20, (byte)(60 - fold + line), (byte)(170 - fold + line)));
        }
        using var enhanced = ImageLoader.EnhancePattern(bmp, upscale: 1);
        byte At(int x) => enhanced.GetPixel(x, 200).Red;
        Assert.True(At(100) - At(80) > 40, $"line {At(100)} vs background {At(80)}");      // the line now stands out
        Assert.True(Math.Abs(At(250) - At(80)) < 25, $"fold {At(250)} vs background {At(80)}"); // the fold is mostly gone
    }

    [Fact]
    public void Landmark_regions_cover_the_areas_around_logo_crest_and_above_sponsor()
    {
        var lm = LandmarkSet.From(10, [280, 280, 100, 70], [660, 260, 150, 130], [330, 420, 400, 150])!;
        var regions = lm.Regions().ToDictionary(r => r.Key, r => r.Region);
        Assert.Equal(["logo", "crest", "sponsor"], regions.Keys);
        Assert.All(regions.Values, r => Assert.True(Boxes.InRange(r)));
        Assert.True(regions["logo"][0] < 280 && regions["logo"][0] + regions["logo"][2] > 380);   // logo is inside, with margin
        Assert.True(regions["sponsor"][1] < 420);                                                 // reaches above the sponsor
        Assert.Equal(lm, LandmarkSet.Parse(lm.ToJson()));
        Assert.Null(LandmarkSet.From(10, [1200, 600, 200, 150], [660, 260, 150, 130], []));       // pixels: none trusted
    }

    [Fact]
    public void Implausible_landmarks_are_rejected()
    {
        int[] shirt = [300, 250, 400, 350];
        // Good: logo and crest side by side on the chest, sponsor below, all inside the shirt.
        Assert.NotNull(LandmarkSet.From(null, [380, 300, 40, 30], [560, 290, 50, 50], [400, 360, 180, 70], shirt));
        // "Logo" on the player's face, above the shirt.
        Assert.Null(LandmarkSet.From(null, [450, 120, 60, 60], [560, 290, 50, 50], [400, 360, 180, 70], shirt));
        // Crest down at the shorts, far below the logo and the sponsor.
        Assert.Null(LandmarkSet.From(null, [380, 300, 40, 30], [520, 700, 50, 50], [400, 360, 180, 70], shirt));
        // Logo below the sponsor.
        Assert.Null(LandmarkSet.From(null, [380, 470, 40, 30], [560, 470, 50, 50], [400, 360, 180, 70], null));
    }

    [Fact]
    public void Negative_inverts_the_enhanced_view()
    {
        using var bmp = new SkiaSharp.SKBitmap(200, 200);
        for (var y = 0; y < 200; y++) for (var x = 0; x < 200; x++)
            bmp.SetPixel(x, y, new SkiaSharp.SKColor(20, (byte)(x is 50 or 51 ? 63 : 60), (byte)(x is 50 or 51 ? 173 : 170)));
        using var pos = ImageLoader.EnhancePattern(bmp, 1);
        using var neg = ImageLoader.EnhancePattern(bmp, 1, negative: true);
        Assert.True(pos.GetPixel(50, 100).Red > pos.GetPixel(30, 100).Red);   // line lighter than fabric
        Assert.True(neg.GetPixel(50, 100).Red < neg.GetPixel(30, 100).Red);   // and darker in the negative
    }

    [Fact]
    public void Cost_uses_model_prices_cache_rates_and_batch_discount()
    {
        // Opus: 1M plain input $4, 1M cache writes $5, 1M cache reads $0.20, 1M output $20.
        Assert.Equal(29.20m, Wornprint.Core.Pricing.Cost("claude-opus-5-5", 1_000_000, 1_000_000, 1_000_000, 1_000_000, batch: false));
        // Haiku in a batch is half price: (0.10 + 0.50) / 2.
        Assert.Equal(0.30m, Wornprint.Core.Pricing.Cost("claude-haiku-5-5", 1_000_000, 0, 0, 1_000_000, batch: true));
    }

    [Fact]
    public void Design_level_agreement_earns_nothing()
    {
        // Sponsor present, badge present, sleeve patch present: true of every shirt of the kit.
        var generic = new[]
        {
            S(F(Permanence.Permanent, 2), FindingResult.Consistent),
            S(F(Permanence.Permanent, 2), FindingResult.Consistent),
            S(F(Permanence.Permanent, 1), FindingResult.Consistent),
        };
        var r = EvidenceScorer.Score(generic, true);
        Assert.Equal(0, r.Score);
        Assert.Equal(MatchVerdict.Inconclusive, r.Verdict);
        Assert.All(r.Weights, w => Assert.Equal(0, w));
    }

    [Fact]
    public void Keys_change_when_any_input_changes()
    {
        Assert.Equal(InvestigationRunner.Key("a", "b"), InvestigationRunner.Key("a", "b"));
        Assert.NotEqual(InvestigationRunner.Key("a", "b"), InvestigationRunner.Key("a", "c"));
        Assert.NotEqual(InvestigationRunner.Key("ab", "c"), InvestigationRunner.Key("a", "bc"));
    }

    [Fact]
    public void Matching_name_and_number_goes_forward_even_if_scan_thinks_kit_differs()
    {
        // Regression: shirt typed as 2024-25 but actually 2019-20, so the scan said "wrong kit" for a clear
        // PICKFORD 1 back shot and nothing reached the detailed comparison.
        var ctx = new MatchContext("", "", "", "", "", "");
        var scan = new ScanResult("Good", ctx, [new("centre, back to camera", "yellow GK", "1", "PICKFORD", "Back", 5, "No", "Yes")]);
        var rows = InvestigationRunner.ToSightings(1, new SourceImage { Id = 14 }, scan);
        Assert.True(rows.Single().IsCandidate);
    }
}
