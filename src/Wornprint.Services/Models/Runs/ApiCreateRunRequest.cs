namespace Wornprint.Services.Models.Runs;

/// <param name="CostCapUsd">Optional: stop scanning and comparing once the run has spent this much (US dollars).</param>
public sealed record ApiCreateRunRequest(int ShirtId, int LibraryId, bool Economy = false, decimal? CostCapUsd = null);
