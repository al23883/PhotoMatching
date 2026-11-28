namespace Wornprint.Services.Models.Libraries;

/// <summary>Summary is null for libraries that are not indexed on creation (anything but a folder).</summary>
public sealed record ApiLibraryCreatedResponse(int Id, ApiIndexSummaryResponse? Summary);
