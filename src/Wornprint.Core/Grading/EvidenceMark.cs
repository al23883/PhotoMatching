using System.Text.RegularExpressions;
using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;

namespace Wornprint.Core.Grading;

/// <summary>A numbered circle on an evidence photo and its one-line caption ("Crest placement: matches").</summary>
/// <param name="MatchBox">The circle on the match-photo crop, in thousandths of the crop.</param>
/// <param name="RefBox">The circle on the customer's-shirt crop, in thousandths of the crop (null when the feature isn't on any of
/// the customer's photos). The crop is the evidence photo's own, or this mark's <paramref name="ShirtCrop"/> when it has one.</param>
/// <param name="Confirmed">A confirmed detail (see <see cref="FeatureAreas.IsConfirmed"/>): always shown on the report.</param>
/// <param name="FeatureId">The shirt feature marked, so a person can move or resize its circle (null on reports issued before it was kept).</param>
/// <param name="ShirtImageId">Set when the feature was found on a different customer photo from the evidence photo's own
/// (say a sponsor close-up): that photo, so the feature is still shown on the customer's shirt.</param>
/// <param name="ShirtCrop">The crop of <paramref name="ShirtImageId"/> around the feature, in thousandths of that photo.</param>
/// <param name="Detail">What was seen, in a short sentence from the comparison ("Crack in the second letter matches"), for the
/// numbered list of matching features. Null when nothing was recorded.</param>
public sealed record EvidenceMark(int Number, FeatureArea Area, bool Matches, string Caption, int[]? MatchBox, int[]? RefBox, bool Confirmed = false,
    int? FeatureId = null, int? ShirtImageId = null, int[]? ShirtCrop = null, string? Detail = null);
