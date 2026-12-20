namespace Veriworn.Services.Models.Comparisons;

/// <summary>
/// The words of one detail, edited by hand. Description: what the detail is (the shirt's own, so every photo follows);
/// null leaves it. Observation: what was seen in this photo, printed on the report; blank puts the standard text for the answer back.
/// </summary>
public sealed record ApiFindingTextRequest(string? Description, string? Observation);
