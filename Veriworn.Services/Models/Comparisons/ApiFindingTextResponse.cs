namespace Veriworn.Services.Models.Comparisons;

/// <summary>A detail's words as saved. AiObservation: the AI's own text, when something else is shown in its place.</summary>
public sealed record ApiFindingTextResponse(string? FeatureDescription, string Observation, string? AiObservation);
