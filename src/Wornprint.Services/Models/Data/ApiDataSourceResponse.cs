namespace Wornprint.Services.Models.Data;

/// <summary>Where size records came from, with how many there are.</summary>
public sealed record ApiDataSourceResponse(int SourceId, string Name, string? BaseUrl, string? Notes, int Records, DateTime CreatedUtc);
