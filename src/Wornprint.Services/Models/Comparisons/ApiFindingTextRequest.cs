namespace Wornprint.Services.Models.Comparisons;

/// <summary>
/// The words of one detail, edited by hand. Description: what the detail is (the shirt's own, so every photo follows);
/// null leaves it. Observation: what was seen in this photo, printed on the report; blank puts the AI's text back.
/// </summary>
public sealed record ApiFindingTextRequest(string? Description, string? Observation);
