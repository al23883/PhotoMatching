namespace Wornprint.Services.Models.Grading;

/// <summary>A game the shirt is photo-matched to: its name, its match photos, and whether it sets the grade.</summary>
public sealed record ApiMatchedGameResponse(string Game, int Photos, bool SetsGrade);
