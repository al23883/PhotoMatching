using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Grading;
using Veriworn.Services.Matching;

namespace Veriworn.Tests;

/// <summary>What was seen in a photo always agrees with the answer that counts.</summary>
public class FindingWordingTests
{
    private const string Ai = "Spikes hang below the Z, as on the reference.";
    private const string AiShown = "Spikes hang below the Z, as on your shirt.";

    private static FeatureFinding Finding(FindingResult result, string certainty, FeatureAnswer? mine, bool rejected = false) =>
        new() { Observation = Ai, Result = result, Certainty = certainty, ExaminerAnswer = mine, Rejected = rejected };

    [Theory]
    [InlineData(FindingResult.Consistent, "High", null, false, AiShown)]
    [InlineData(FindingResult.Consistent, "High", FeatureAnswer.Match, false, AiShown)]
    [InlineData(FindingResult.Consistent, "High", FeatureAnswer.NoMatch, false, FindingWording.NoMatch)]
    [InlineData(FindingResult.Consistent, "High", null, true, FindingWording.NotCounted)]
    [InlineData(FindingResult.Inconsistent, "Medium", FeatureAnswer.Match, false, FindingWording.Match)]
    [InlineData(FindingResult.Inconsistent, "Medium", FeatureAnswer.NoMatch, false, AiShown)]
    [InlineData(FindingResult.NotVisible, "Low", null, false, AiShown)]
    [InlineData(FindingResult.NotVisible, "Low", FeatureAnswer.Match, false, FindingWording.Match)]
    [InlineData(FindingResult.Consistent, "High", FeatureAnswer.Partial, false, FindingWording.Partial)]
    [InlineData(FindingResult.Consistent, "High", FeatureAnswer.CantSee, false, FindingWording.Unverifiable)]
    [InlineData(FindingResult.NotVisible, "Low", FeatureAnswer.CantSee, false, AiShown)]
    public void The_text_follows_the_answer(FindingResult result, string certainty, FeatureAnswer? mine, bool rejected, string expected) =>
        Assert.Equal(expected, FindingWording.Of(Finding(result, certainty, mine, rejected)));

    [Fact]
    public void Own_words_show_only_for_the_answer_they_were_written_for()
    {
        var f = Finding(FindingResult.Consistent, "High", FeatureAnswer.Match);
        f.ExaminerObservation = "Same thread pull.";
        f.ExaminerObservationFor = FeatureAnswer.Match;
        Assert.Equal("Same thread pull.", FindingWording.Of(f));

        f.ExaminerAnswer = FeatureAnswer.NoMatch;
        Assert.Equal(FindingWording.NoMatch, FindingWording.Of(f));
        Assert.Equal("This detail looks different in this photo from your shirt", GradingReportBuilder.Seen(f));

        f.ExaminerAnswer = FeatureAnswer.Match;
        Assert.Equal("Same thread pull.", FindingWording.Of(f));
    }
}
