using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Grading;
using Veriworn.Services.Matching;

namespace Veriworn.Tests;

/// <summary>The examiner's own words for a detail are printed in full; the AI's are cut to their first sentence.</summary>
public class ExaminerWordingTests
{
    private static FeatureFinding Finding(string? mine) =>
        new() { Observation = "crack in the letter. It is faint.", ExaminerObservation = mine };

    [Fact]
    public void The_ais_text_is_used_until_it_is_edited()
    {
        Assert.Equal("crack in the letter. It is faint.", FindingWording.Of(Finding(null)));
        Assert.Equal("Crack in the letter", GradingReportBuilder.Seen(Finding(null)));
    }

    [Fact]
    public void Edited_text_is_printed_whole()
    {
        Assert.Equal("my words. Both sentences", FindingWording.Of(Finding("my words. Both sentences")));
        Assert.Equal("My words. Both sentences", GradingReportBuilder.Seen(Finding("my words. Both sentences"))!.TrimEnd('.'));
    }

    [Fact]
    public void A_detail_not_seen_never_counts_as_no_match_by_itself() =>
        Assert.Equal(FeatureAnswer.CantSee, FeatureAreas.AnswerOf(new FeatureFinding { Result = FindingResult.NotVisible, Certainty = "Low" }));
}
