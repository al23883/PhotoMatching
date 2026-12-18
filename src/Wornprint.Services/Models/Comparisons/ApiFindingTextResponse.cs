namespace Wornprint.Services.Models.Comparisons;

/// <summary>A detail's words as saved. AiObservation: the AI's own text, when the examiner's has replaced it.</summary>
public sealed record ApiFindingTextResponse(string? FeatureDescription, string Observation, string? AiObservation);
