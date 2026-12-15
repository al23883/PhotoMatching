using System.Text.RegularExpressions;
using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;

namespace Wornprint.Core.Grading;

/// <summary>
/// One evidence image: a crop of the customer's shirt and of the match photo, with each feature circled (shown close up, one feature at a time).
/// Crops are boxes in thousandths of each original photo (served by /api/crop). Url: the link entered for the match
/// photo, listed instead of the photos when the report shows links (<see cref="GradingReport.PhotosAsLinks"/>).
/// Result: the photo's comparison result as printed ("Match", "Probable match", "Inconclusive", "Not a match").
/// </summary>
public sealed record EvidencePhoto(
    int ComparisonId, int SourceImageId, int[] MatchCrop, int? ShirtImageId, int[]? ShirtCrop,
    string Game, string? Credit, IReadOnlyList<EvidenceMark> Marks, string? Url = null, string? Result = null);
