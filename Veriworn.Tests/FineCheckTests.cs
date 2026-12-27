using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Investigations;
using Veriworn.Services.Vision;

namespace Veriworn.Tests;

public class FineCheckTests
{
    private static int _id = 9000;

    /// <summary>Three pattern features and one crest placement, all unique and permanent.</summary>
    private static Dictionary<int, ShirtFeature> Features() =>
        new[] { FeatureArea.FabricPattern, FeatureArea.FabricPattern, FeatureArea.FabricPattern, FeatureArea.CrestPlacement }
            .Select(a => new ShirtFeature { Id = ++_id, Area = a, Permanence = Permanence.Permanent, Distinctiveness = 4 })
            .ToDictionary(f => f.Id);

    private static Comparison Photo(string game, Dictionary<int, ShirtFeature> features, FindingResult result = FindingResult.Consistent,
        string certainty = "Medium", MatchVerdict verdict = MatchVerdict.Match)
    {
        var id = ++_id;
        return new Comparison
        {
            Id = id,
            Verdict = verdict,
            Sighting = new Sighting { SourceImage = new SourceImage { Id = id, EventName = game } },
            Findings = features.Keys.Select(f => new FeatureFinding { ShirtFeatureId = f, Result = result, Certainty = certainty, Observation = "First look." }).ToList(),
        };
    }

    private static FineCheckResult Answers(Dictionary<int, ShirtFeature> features, params string[] results) =>
        new(features.Keys.Zip(results, (id, r) => new FineCheckFinding(id, r, "High", "Band peak touches the S.", "Band peak touches the S.")).ToList(), "Checked.");

    [Fact]
    public void Fine_check_answers_replace_the_first_look_and_keep_it_in_the_note()
    {
        var features = Features();
        var c = Photo("Roma v Everton", features);

        InvestigationRunner.ApplyFineCheck(c, Answers(features, "Same", "Different", "CantTell", "Same"), features);

        var f = c.Findings;
        Assert.Equal((FindingResult.Consistent, "High"), (f[0].Result, f[0].Certainty));
        Assert.Equal((FindingResult.Inconsistent, "High"), (f[1].Result, f[1].Certainty));
        Assert.Equal((FindingResult.NotVisible, "Low"), (f[2].Result, f[2].Certainty));
        Assert.All(f, x => Assert.StartsWith(InvestigationRunner.FineCheckMark, x.Observation));
        Assert.Contains("First look: Consistent (Medium)", f[0].Observation);
    }

    [Fact]
    public void A_clear_difference_in_the_fine_check_rules_the_photo_out()
    {
        var features = Features();
        var c = Photo("Roma v Everton", features);

        InvestigationRunner.ApplyFineCheck(c, Answers(features, "Same", "Different", "Same", "Same"), features);
        InvestigationRunner.Rescore(c, features);

        Assert.Equal(MatchVerdict.NotMatch, c.Verdict);
    }

    [Fact]
    public void A_feature_that_is_the_same_in_two_games_stops_counting()
    {
        var features = Features();
        var spurs = Photo("Tottenham v Everton", features);
        var roma = Photo("Roma v Everton", features);
        InvestigationRunner.ApplyFineCheck(spurs, Answers(features, "Same", "Same", "Same", "Same"), features);
        // Only the first feature is the same at Roma; the rest can't be resolved there.
        InvestigationRunner.ApplyFineCheck(roma, Answers(features, "Same", "CantTell", "CantTell", "CantTell"), features);

        var changed = InvestigationRunner.ApplyKitControl([spurs, roma]);
        foreach (var c in changed) InvestigationRunner.Rescore(c, features);
        InvestigationRunner.Rescore(spurs, features);

        Assert.Equal(2, changed.Count);
        var first = features.Keys.First();
        Assert.All(new[] { spurs, roma }, c => Assert.Equal("Low", c.Findings.Single(f => f.ShirtFeatureId == first).Certainty));
        Assert.Contains(InvestigationRunner.KitControlMark, spurs.Findings[0].Observation);
        // Tottenham keeps its other two pattern features, so it still counts as a match (the crest's place alone adds nothing).
        Assert.Equal(MatchVerdict.Match, spurs.Verdict);
        Assert.Equal(2, spurs.Score);
    }

    [Fact]
    public void Features_the_same_on_one_game_only_still_count()
    {
        var features = Features();
        var spurs = Photo("Tottenham v Everton", features);
        var spurs2 = Photo("Tottenham v Everton", features);
        InvestigationRunner.ApplyFineCheck(spurs, Answers(features, "Same", "Same", "Same", "Same"), features);
        InvestigationRunner.ApplyFineCheck(spurs2, Answers(features, "Same", "Same", "Same", "Same"), features);

        Assert.Empty(InvestigationRunner.ApplyKitControl([spurs, spurs2]));
    }

    [Fact]
    public void Shortlist_skips_ruled_out_and_already_checked_photos_and_respects_the_cap()
    {
        var features = Features();
        var match = Photo("Roma v Everton", features);
        var unsure = Photo("Tottenham v Everton", features, certainty: "Low", verdict: MatchVerdict.Inconclusive);
        var ruledOut = Photo("Leeds v Everton", features, FindingResult.Inconsistent, "High", MatchVerdict.NotMatch);
        var checkedAlready = Photo("Burnley v Everton", features);
        checkedAlready.Findings[0].Observation = InvestigationRunner.FineCheckMark + " the same on both shirts.";

        var all = new[] { unsure, ruledOut, checkedAlready, match };
        var list = InvestigationRunner.FineCheckShortlist(all, features, patternVaries: true, max: 8);

        Assert.Equal([match.Id, unsure.Id], list.Select(c => c.Id));
        Assert.Single(InvestigationRunner.FineCheckShortlist(all, features, true, max: 1));
    }

    [Fact]
    public void Shortlist_puts_a_game_with_a_full_match_before_one_with_a_single_photo()
    {
        var features = Enumerable.Range(0, 5).Select(_ => new ShirtFeature { Id = ++_id, Area = FeatureArea.FabricPattern, Permanence = Permanence.Permanent, Distinctiveness = 4 })
            .ToDictionary(f => f.Id);
        var single = Photo("Leeds v Everton", features, certainty: "High");
        var full = Enumerable.Range(0, 3).Select(_ => Photo("Roma v Everton", features, certainty: "High")).ToList();
        foreach (var c in full) c.Review = ReviewStatus.Confirmed;

        var list = InvestigationRunner.FineCheckShortlist([single, .. full], features, patternVaries: true, max: 8);

        Assert.Equal([.. full.Select(c => c.Id), single.Id], list.Select(c => c.Id));
    }

    [Fact]
    public void Only_unique_placement_and_pattern_features_are_fine_checked()
    {
        var features = new[]
        {
            new ShirtFeature { Id = 1, Area = FeatureArea.MudAndStains },
            new ShirtFeature { Id = 2, Area = FeatureArea.KitDesign },
            new ShirtFeature { Id = 3, Area = FeatureArea.CrestPlacement },
            new ShirtFeature { Id = 4, Area = FeatureArea.FabricPattern },
        };
        Assert.Equal([4, 3], InvestigationRunner.FineCheckFeatures(features, patternVaries: true, max: 10).Select(f => f.Id));
        // When the kit's pattern falls the same on every shirt, pattern features aren't unique.
        Assert.Equal([3], InvestigationRunner.FineCheckFeatures(features, patternVaries: false, max: 10).Select(f => f.Id));
    }

    [Fact]
    public void A_fine_checked_comparison_is_recognised_so_plain_runs_compare_it_afresh()
    {
        var features = Features();
        var c = Photo("Roma v Everton", features);
        Assert.False(InvestigationRunner.WasFineChecked(c));
        InvestigationRunner.ApplyFineCheck(c, Answers(features, "Same", "CantTell", "CantTell", "CantTell"), features);
        Assert.True(InvestigationRunner.WasFineChecked(c));
    }

    [Fact]
    public void A_box_on_the_close_up_maps_back_onto_the_whole_photo()
    {
        int[] closeUp = [200, 100, 500, 400];
        Assert.Equal([250, 140, 100, 40], InvestigationRunner.ToPhotoBox([100, 100, 200, 100], closeUp));
        Assert.Null(InvestigationRunner.ToPhotoBox([], closeUp));
        Assert.Null(InvestigationRunner.ToPhotoBox([100, 100, 2000, 100], closeUp));
    }
}
