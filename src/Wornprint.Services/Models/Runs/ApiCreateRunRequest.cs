namespace Wornprint.Services.Models.Runs;

public sealed record ApiCreateRunRequest(int ShirtId, int LibraryId, bool Economy = false);
