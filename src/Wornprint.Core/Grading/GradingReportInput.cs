using System.Text.RegularExpressions;
using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;

namespace Wornprint.Core.Grading;

/// <summary>Everything a report is built from. Comparisons must include their findings and their sighting's photo.</summary>
public sealed record GradingReportInput(
    Shirt Shirt,
    GradingAnswers Answers,
    GradeOutcome Outcome,
    IReadOnlyList<GameScore> Games,
    IReadOnlyList<Comparison> Comparisons,
    IReadOnlyDictionary<int, ShirtFeature> Features,
    int ImagesAnalysed,
    string? Reference,
    string? AuthenticatedBy,
    DateTime? IssuedUtc,
    string? VerifyUrl,
    string? CompanyName = null,
    int? ShirtImageId = null);
