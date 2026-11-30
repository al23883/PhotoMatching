namespace Wornprint.Services.Models.Accuracy;

/// <summary>
/// How the app's verdicts compare with the photos examiners in the current company confirmed or rejected:
/// as reported at the time, and re-scored with today's rules (from the stored findings, so no AI cost).
/// </summary>
public sealed record ApiAccuracyResponse(
    int Reviewed, int Confirmed, int Rejected,
    ApiAccuracyTallyResponse AsReported, ApiAccuracyTallyResponse WithTodaysRules,
    List<ApiAccuracyCaseResponse> Disagreements);
