namespace Wornprint.Services.Models.Libraries;

/// <summary>What indexing a library found.</summary>
public sealed record ApiIndexSummaryResponse(int Total, int Added, int Updated, int Missing);
