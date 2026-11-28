namespace Wornprint.Services.Models.Runs;

public sealed record ApiComparisonSightingResponse(string PositionInFrame, string ViewAngle, string? SquadNumber, string? NameOnBack, string? ContextClues);
