using Veriworn.Core.Enum;

namespace Veriworn.Services.Matching;

/// <summary>The result for one game.</summary>
/// <param name="Score">Not a score out of 100: the number of different unique features that match across the matching photos (all alignment details together count as one at most).</param>
/// <param name="PhotosCombined">Matching photos, counting a burst of near-identical shots once.</param>
/// <param name="PhotosSetAside">Photos not used: not this player or shirt, rejected by the examiner, or not enough to match.</param>
/// <param name="DistinctiveAgreements">Different unique features matching (same as Score).</param>
/// <param name="Confirmed">
/// The photos' details name the game. The match date isn't needed: it is only shown when it is known.
/// </param>
/// <param name="MarksLineUp">On an unwashed shirt, a mud or stain mark lines up in at least one matching photo (extra evidence; no grade needs it).</param>
/// <param name="AiSuggestedMatches">Graded from the examiner's decisions: photos not yet reviewed that the AI reads as a match.</param>
/// <param name="AiContradictionsAwaiting">Graded from the examiner's decisions: photos not yet reviewed that the AI reads as contradicting the shirt.</param>
/// <param name="OtherShirtComparisonIds">Photos that clearly don't fit in a game with a matching photo: another shirt the player wore, left out.</param>
public sealed record GameScore(
    string Game, MatchVerdict Verdict, int Score, int PhotosCombined, int PhotosSetAside,
    int DistinctiveAgreements, IReadOnlyList<int> AgreeingFeatureIds, string Explanation,
    GameMatchLevel Level = GameMatchLevel.None, bool Confirmed = false, bool MarksLineUp = false,
    int NonMudAgreements = 0, IReadOnlyList<int>? MatchingComparisonIds = null, IReadOnlyList<int>? ContradictingComparisonIds = null,
    string? EventName = null, DateOnly? EventDate = null, int AiSuggestedMatches = 0, int AiContradictionsAwaiting = 0,
    IReadOnlyList<int>? OtherShirtComparisonIds = null);
