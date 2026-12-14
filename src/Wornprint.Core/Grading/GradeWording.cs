using Wornprint.Core.Matching;

namespace Wornprint.Core.Grading;

/// <summary>Signature results (spec section 1, signature add-on). Kept entirely separate from the shirt grade.</summary>
public enum SignatureResult { NoSignature, NotChecked, AuthenticPhotoMatched, Authentic, Inconclusive, NotAuthentic }

/// <summary>
/// The fixed wording of spec section 6: one sentence per grade, the same on every report. Only the bracketed
/// placeholders are filled in; nothing else is ever written freely.
/// </summary>
public static class GradeWording
{
    /// <param name="player">The player's name spelled exactly as on the shirt.</param>
    public static string Summary(GradeOutcome outcome, GradingAnswers answers, string? player, string? season)
    {
        if (outcome.Grade is not { } g) return "Not graded yet.";
        var game = outcome.MatchedGame?.EventName ?? outcome.MatchedGame?.Game ?? "the matched game";
        var date = outcome.MatchedGame?.EventDate is { } d ? d.ToString("d MMMM yyyy") : "an unconfirmed date";
        var photos = outcome.MatchedGame?.PhotosCombined ?? 0;
        return g switch
        {
            Grade.G10Star => $"Your shirt has been photo-matched to {game} on {date} in 3 match photos and remains unwashed, with match marks visible in the photos.",
            Grade.G10 => $"Your shirt has been photo-matched to {game} on {date} in 3 match photos.",
            Grade.G9 => $"Your shirt has been photo-matched to {game} on {date} in {photos} match photo{(photos == 1 ? "" : "s")}, with nothing contradicting it.",
            Grade.G8 => "Your shirt is match worn and unwashed, supported by documented provenance. No match photo has been found yet.",
            Grade.G7 => "Your shirt is match worn, supported by documented provenance. It has been washed and no match photo has been found yet.",
            Grade.G6 => $"Your shirt is a match-issued shirt prepared for {Or(answers.ProvenanceGame, "the documented game")}, confirmed by documented provenance, with no evidence it was worn.",
            Grade.G5 => $"Your shirt is a confirmed player-spec shirt for {Or(player, "the player")}, {Or(season, "the season")}.",
            Grade.G4 => "Your shirt is authentic, but player-spec or player use could not be confirmed.",
            Grade.G3 => $"Your shirt did not pass. Details were found that don't fit the claimed {(outcome.DoesNotFit.Count > 0 ? string.Join(" / ", outcome.DoesNotFit) : "season")}.",
            Grade.G2 => "Your shirt did not pass. Several details don't fit, or the match photos contradict it.",
            _ => "Your shirt did not pass. It does not appear to be genuine.",
        };
    }

    /// <summary>The signature line, added under the grade sentence when the shirt is signed.</summary>
    public static string? SignatureLine(SignatureResult result, string? authenticator) => result switch
    {
        SignatureResult.NoSignature => null,
        SignatureResult.NotChecked => "This shirt carries a signature, which was not authenticated.",
        _ => $"The signature has been authenticated as {SignatureLabel(result)} by {Or(authenticator, "our signature authenticator")}.",
    };

    public static string SignatureLabel(SignatureResult r) => r switch
    {
        SignatureResult.AuthenticPhotoMatched => "Authentic – photo-matched",
        SignatureResult.Authentic => "Authentic",
        SignatureResult.Inconclusive => "Inconclusive",
        SignatureResult.NotAuthentic => "Not authentic",
        SignatureResult.NotChecked => "Not checked",
        _ => "No signature",
    };

    /// <param name="photos">The confirmed match photos behind a partial photo match, named instead of "1–2".</param>
    public static string PhotoMatchLabel(PhotoMatchResult p, int? photos = null) => p switch
    {
        PhotoMatchResult.SinglePhoto when photos > 0 => $"Yes ({photos} photo{(photos == 1 ? "" : "s")})",
        PhotoMatchResult.ThreePhotos => "Yes (3 photos)",
        PhotoMatchResult.SinglePhoto => "Yes (1–2 photos)",
        _ => "No",
    };

    /// <summary>The fixed caption style of spec section 5, naming the feature by where it is: "Fabric pattern, left chest: matches".</summary>
    public static string Caption(Domain.FeatureArea area, bool matches, string? reason = null, string? location = null)
    {
        var name = string.IsNullOrWhiteSpace(location) ? FeatureAreas.Label(area) : $"{FeatureAreas.Label(area)}, {location}";
        return matches ? $"{name}: matches" : $"{name}: does not match – {reason}";
    }

    private static string Or(string? value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
}
