namespace Wornprint.Services.Models.Accuracy;

/// <summary>How many reviewed photos fall in each outcome (see <c>AccuracyOutcome</c>).</summary>
public sealed record ApiAccuracyTallyResponse(int Agreed, int Cautious, int MissedMatches, int FalseMatches);
