using Veriworn.Core.Enum;
using Veriworn.Core.Models;

namespace Veriworn.Services.Matching;

/// <summary>
/// What was seen in the photo for one detail, as shown and printed. It always agrees with the answer that counts: the
/// examiner's own words while the answer they were written for stands, the AI's text (in <see cref="PlainEnglish"/>) while its reading stands, and
/// otherwise a fixed sentence saying what the examiner decided. The sentences are fixed (never written by the AI), so
/// changing an answer can't put evidence nobody saw on a report. Nothing is overwritten: change the answer back and the
/// earlier text returns.
/// </summary>
public static class FindingWording
{
    public const string Match = "This detail looks the same in this photo as on your shirt. Set by the examiner.";
    public const string NoMatch = "This detail looks different in this photo from your shirt. Set by the examiner.";
    public const string Partial = "This detail partly matches your shirt in this photo, but not clearly enough to count. Set by the examiner.";
    public const string Unverifiable = "This detail can't be verified in this photo. Set by the examiner.";
    public const string NotCounted = "This detail isn't counted as a match in this photo. Set by the examiner.";

    public static string Of(FeatureFinding f) => OwnWords(f) ?? WithoutOwnWords(f);

    /// <summary>The examiner's own words, when they were written for the answer the detail has now.</summary>
    public static string? OwnWords(FeatureFinding f) =>
        f.ExaminerObservationFor is { } answer && answer != FeatureAreas.AnswerOf(f) ? null : f.ExaminerObservation;

    /// <summary>The text shown when the examiner hasn't written their own for this answer.</summary>
    public static string WithoutOwnWords(FeatureFinding f)
    {
        var answer = FeatureAreas.AnswerOf(f);
        if (answer == FeatureAreas.Answer(f.Result, f.Certainty)) return AiText(f);
        return answer switch
        {
            FeatureAnswer.Match => Match,
            FeatureAnswer.NoMatch => NoMatch,
            FeatureAnswer.Partial => Partial,
            _ when f.ExaminerAnswer == FeatureAnswer.CantSee => Unverifiable,
            _ => NotCounted,
        };
    }

    /// <summary>The AI's own text, when something else is shown in its place.</summary>
    public static string? HiddenAiText(FeatureFinding f) => Of(f) == AiText(f) ? null : AiText(f);

    private static string AiText(FeatureFinding f) => PlainEnglish.Of(f.Observation);
}
