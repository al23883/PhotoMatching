namespace Wornprint.Services.Models.Runs;

/// <param name="ShirtBox">Where the player's shirt is in the photo ([x, y, w, h] in thousandths), if it was found.</param>
public sealed record ApiComparisonSightingResponse(string PositionInFrame, string ViewAngle, string? SquadNumber, string? NameOnBack, string? ContextClues,
    int[]? ShirtBox = null);
