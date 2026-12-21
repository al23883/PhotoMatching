namespace Veriworn.Services.Models.Runs;

/// <param name="CostCapUsd">Optional: stop scanning and comparing once the run has spent this much (US dollars).</param>
/// <param name="FromScratch">Reuse nothing from earlier runs: analyse the shirt, then scan and compare every photo again (costs a full run).</param>
/// <param name="Reanalyse">Analyse the shirt's own photos again first, as when they have changed since it was last analysed.</param>
public sealed record ApiCreateRunRequest(int ShirtId, int LibraryId, bool Economy = false, decimal? CostCapUsd = null, bool FromScratch = false, string? Model = null,
    bool Reanalyse = false);
