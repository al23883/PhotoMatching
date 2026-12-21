using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Vision;

namespace Veriworn.Tests;

/// <summary>The request behind Rewrite With AI: the examiner's decision and the detail on both shirts.</summary>
public class FindingRewriteTests
{
    private static List<VisionPart> Parts(FeatureAnswer answer, string? matchBox, int[]? playerBox = null) => FindingRewriteRequest.Parts(
        new FeatureFinding { Result = FindingResult.Consistent, Certainty = "High", Observation = "Same.", ExaminerAnswer = answer, MatchBox = matchBox },
        new ShirtFeature { Description = "A peak under the A", RefBox = "400,400,100,60" }, 1, 2, playerBox);

    [Theory]
    [InlineData(FeatureAnswer.Match, "this detail MATCHES.")]
    [InlineData(FeatureAnswer.Partial, "this detail PARTLY MATCHES.")]
    [InlineData(FeatureAnswer.NoMatch, "this detail DOES NOT MATCH.")]
    public void States_the_examiners_decision_not_the_ais(FeatureAnswer answer, string expected) =>
        Assert.EndsWith(expected, Parts(answer, "0,0,50,50").Last().Text);

    [Fact]
    public void Shows_the_detail_on_both_shirts()
    {
        var crops = Parts(FeatureAnswer.Match, "0,0,50,50").Where(p => p.ImageFileId is not null).ToList();
        Assert.Equal([1, 1, 2, 2], crops.Select(p => p.ImageFileId!.Value));
        Assert.Equal([355, 335, 190, 190], crops[0].CropBox!);
        Assert.Equal([0, 0, 140, 140], crops[2].CropBox!);   // kept inside the photo
    }

    [Fact]
    public void Shows_the_players_shirt_when_the_detail_was_never_located() =>
        Assert.Equal([100, 200, 300, 400], Parts(FeatureAnswer.NoMatch, null, [100, 200, 300, 400]).Last(p => p.ImageFileId is not null).CropBox!);
}
