using Veriworn.Core.Enum;

namespace Veriworn.Services.Matching;

/// <summary>The result for one game.</summary>
/// <param name="Score">Not a score out of 100: the number of different unique features that match across the matching photos.</param>
/// <param name="PhotosCombined">Matching photos, counting a burst of near-identical shots once.</param>
/// <param name="PhotosSetAside">Photos not used: not this player or shirt, rejected by the examiner, or not enough to match.</param>
/// <param name="DistinctiveAgreements">Different unique features matching (same as Score).</param>
/// <param name="Confirmed">
/// The game and date are known from the photo captions. The spec also wants them checked against the fixture list;
/// that check is not built yet, so for now the caption metadata (event name and date) is taken as confirmation.
/// </param>
/// <param name="MarksLineUp">On an unwashed shirt, a mud or stain mark lines up in at least one matching photo (needed for 10★).</param>
/// <param name="AiSuggestedMatches">Graded from the examiner's decisions: photos not yet reviewed that the AI reads as a match.</param>
/// <param name="AiContradictionsAwaiting">Graded from the examiner's decisions: photos not yet reviewed that the AI reads as contradicting the shirt.</param>
public sealed record GameScore(
    string Game, MatchVerdict Verdict, int Score, int PhotosCombined, int PhotosSetAside,
    int DistinctiveAgreements, IReadOnlyList<int> AgreeingFeatureIds, string Explanation,
    GameMatchLevel Level = GameMatchLevel.None, bool Confirmed = false, bool MarksLineUp = false,
    int NonMudAgreements = 0, IReadOnlyList<int>? MatchingComparisonIds = null, IReadOnlyList<int>? ContradictingComparisonIds = null,
    string? EventName = null, DateOnly? EventDate = null, int AiSuggestedMatches = 0, int AiContradictionsAwaiting = 0);
