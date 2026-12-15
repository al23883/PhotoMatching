using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;
using Wornprint.Data.Services;

namespace Wornprint.Tests;

/// <summary>Grading verdicts against examiners' decisions, and the evidence pack's spreadsheets.</summary>
public class AccuracyAndExportTests
{
    [Theory]
    [InlineData(MatchVerdict.Match, ReviewStatus.Confirmed, AccuracyOutcome.Agreed)]
    [InlineData(MatchVerdict.ProbableMatch, ReviewStatus.Confirmed, AccuracyOutcome.Agreed)]
    [InlineData(MatchVerdict.Inconclusive, ReviewStatus.Confirmed, AccuracyOutcome.Cautious)]
    [InlineData(MatchVerdict.NotMatch, ReviewStatus.Confirmed, AccuracyOutcome.MissedMatch)]
    [InlineData(MatchVerdict.NotMatch, ReviewStatus.Rejected, AccuracyOutcome.Agreed)]
    [InlineData(MatchVerdict.Inconclusive, ReviewStatus.Rejected, AccuracyOutcome.Cautious)]
    [InlineData(MatchVerdict.ProbableMatch, ReviewStatus.Rejected, AccuracyOutcome.FalseMatch)]
    [InlineData(MatchVerdict.Match, ReviewStatus.Rejected, AccuracyOutcome.FalseMatch)]
    public void Verdicts_are_graded_against_the_examiner(MatchVerdict verdict, ReviewStatus review, AccuracyOutcome expected) =>
        Assert.Equal(expected, Accuracy.Grade(verdict, review));

    [Fact]
    public void Unreviewed_photos_are_not_graded() => Assert.Null(Accuracy.Grade(MatchVerdict.Match, ReviewStatus.Unreviewed));
}
