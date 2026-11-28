namespace Wornprint.Services.Models.Runs;

public sealed record ApiComparisonImageResponse(int Id, string ExternalKey, string? Caption, string? EventName, DateOnly? EventDate, string? Credit, string Event);
