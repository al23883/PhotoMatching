using Veriworn.Core.Enum;
using Veriworn.Services.Matching;

namespace Veriworn.Services.Grading;

/// <summary>
/// The fixed wording of spec section 6: one sentence per grade, the same on every report. Only the bracketed
/// placeholders are filled in; nothing else is ever written freely.
/// </summary>
public static class GradeWording
{
    /// <param name="player">The player's name spelled exactly as on the shirt.</param>
    public static string Summary(GradeOutcome outcome, GradingAnswers answers, string? player, string? season)
    {
        if (answers.Service == ReportService.SignatureOnly)
            return outcome.SignaturePassed switch
            {
                true => "The signature has been checked and graded Authentic. This was a signature-only check: the shirt itself wasn't graded.",
                false => "The signature did not pass. A failed signature gets no grade, report or certificate.",
                _ => "Not graded yet.",
            };
        // Failed by the examiner, not by a detail that doesn't fit.
        if (outcome.Failed && answers.IsManualFail && outcome.DoesNotFit.Count == 0 && answers.Genuine != YesNoCantTell.No)
            return "Your shirt did not pass authentication, from our physical inspection and the evidence supplied, so no grade is given.";
        if (outcome.Failed)
            return $"Your shirt did not pass authentication. Details were found that don't fit the claimed {(outcome.DoesNotFit.Count > 0 ? string.Join(" / ", outcome.DoesNotFit) : "shirt")}, so no grade is given.";
        if (outcome.Grade is not { } g) return "Not graded yet.";
        if (outcome.Manual)
            return $"Your shirt has been graded {(g == Grade.Authentic ? "Authentic" : Grades.Label(g))} by hand, from our physical inspection and the evidence supplied. It hasn't been photo-matched to a game.";
        var game = outcome.MatchedGame?.EventName ?? outcome.MatchedGame?.Game ?? "the matched game";
        var date = outcome.MatchedGame?.EventDate is { } d ? $" on {d:d MMMM yyyy}" : "";
        var photos = outcome.MatchedGame?.PhotosCombined ?? 0;
        var images = $"{photos} match image{(photos == 1 ? "" : "s")}";
        return g switch
        {
            Grade.Iconic => $"Your shirt has been photo-matched to {game}{date} in {images} and remains unwashed.",
            Grade.Proven => $"Your shirt has been photo-matched to {game}{date} in {images} and remains unwashed.",
            Grade.Matched => answers.Alterations.Count > 0
                ? $"Your shirt has been photo-matched to {game}{date} in {images}. It has been altered since the match."
                : $"Your shirt has been photo-matched to {game}{date} in {images}. It has since been washed.",
            Grade.Issued => answers.PlayerSpec == YesNoCantTell.Yes
                ? $"Your shirt was made for {Or(player, "the player")}, {Or(season, "the season")}{(answers.ProvenanceLinksGame && !string.IsNullOrWhiteSpace(answers.ProvenanceGame) ? $", and is documented to {answers.ProvenanceGame.Trim()}" : "")}. It hasn't been proven worn."
                : $"Your shirt is a match-issued shirt prepared for {Or(answers.ProvenanceGame, "a named game")}, confirmed by documented provenance. It hasn't been proven worn.",
            _ => "Your shirt is a genuine shirt, checked and confirmed. No link to the player or a match has been proven.",
        };
    }

    /// <summary>
    /// The short line under the grade's name in the grade box: "Photo-matched in 3 images · Unwashed",
    /// "Match issued · Signed · Not photo-matched", "Genuine shirt · No player or match link proven".
    /// </summary>
    public static string GradeSummary(GradeOutcome outcome, GradingAnswers answers)
    {
        if (answers.Service == ReportService.SignatureOnly) return "Signature checked · Shirt not graded";
        if (outcome.Grade is not { } g) return "";
        var photos = outcome.MatchedGame?.PhotosCombined ?? 0;
        var signed = SignatureCheck.Of(answers) is var sr && SignatureCheck.Passes(sr) ? " · Signed" : "";
        if (outcome.Manual) return $"Graded by hand{signed} · Not photo-matched";
        return g switch
        {
            Grade.Iconic or Grade.Proven => $"Photo-matched in {photos} image{(photos == 1 ? "" : "s")} · Unwashed{signed}",
            Grade.Matched => answers.Alterations.Count > 0 && answers.Washed != true ? $"Photo-matched · Altered{signed}" : $"Photo-matched · Washed{signed}",
            Grade.Issued => $"{(answers.PlayerSpec == YesNoCantTell.Yes && !answers.ProvenanceLinksGame ? "Player issue" : "Match issued")}{signed} · Not photo-matched",
            _ => $"Genuine shirt{signed} · No player or match link proven",
        };
    }

    /// <summary>The signature line, added under the grade sentence when the shirt is signed.</summary>
    public static string? SignatureLine(SignatureResult result, string? authenticator) => result switch
    {
        SignatureResult.NoSignature => null,
        SignatureResult.NotChecked => "This shirt carries a signature, which was not authenticated.",
        SignatureResult.AuthenticPhotoMatched => $"The signature has been graded Authentic by {Or(authenticator, "our signature authenticator")}: it is photo-matched to the player signing this shirt.",
        SignatureResult.Authentic => $"The signature has been graded Authentic by {Or(authenticator, "our signature authenticator")}.",
        _ => $"The signature was checked by {Or(authenticator, "our signature authenticator")} and did not pass, so it is not graded.",
    };

    public static string SignatureLabel(SignatureResult r) => r switch
    {
        // A signature that passes is graded Authentic, however it was proven (the signature line says how).
        SignatureResult.AuthenticPhotoMatched => "Authentic",
        SignatureResult.Authentic => "Authentic",
        SignatureResult.Inconclusive => "Inconclusive",
        SignatureResult.NotAuthentic => "Not authentic",
        SignatureResult.NotChecked => "Not checked",
        _ => "No signature",
    };

    /// <summary>The Photo match row: "Yes, 1 game, 3 images", "Yes, 2 games", "No".</summary>
    /// <param name="photos">The match images behind the grade's game.</param>
    /// <param name="games">How many games the shirt is photo-matched to.</param>
    public static string PhotoMatchLabel(PhotoMatchResult p, int? photos = null, int games = 1) => p switch
    {
        PhotoMatchResult.No => "No",
        _ => $"Yes, {games} game{(games == 1 ? "" : "s")}" + (photos > 0 ? $", {photos} image{(photos == 1 ? "" : "s")}" : ""),
    };

    /// <summary>The fixed caption style of spec section 5, naming the feature by where it is: "Fabric pattern, left chest: matches".</summary>
    public static string Caption(FeatureArea area, bool matches, string? reason = null, string? location = null)
    {
        var name = string.IsNullOrWhiteSpace(location) ? FeatureAreas.Label(area) : $"{FeatureAreas.Label(area)}, {location}";
        return matches ? $"{name}: matches" : $"{name}: does not match – {reason}";
    }

    private static string Or(string? value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
}
