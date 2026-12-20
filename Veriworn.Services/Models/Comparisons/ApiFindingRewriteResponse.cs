namespace Veriworn.Services.Models.Comparisons;

/// <summary>
/// A draft of what was seen, written by the AI to agree with the examiner's answer. Not saved: the examiner checks it
/// first. Supported: false when the AI couldn't clearly see what the examiner decided.
/// </summary>
public sealed record ApiFindingRewriteResponse(string Observation, bool Supported, decimal CostUsd);
