namespace Wornprint.Services.Models.Data;

/// <summary>Counts for the admin Data section's tabs.</summary>
public sealed record ApiDataSummaryResponse(int Players, int Records, int Sources, int Teams, int Competitions, int Countries, int Runs, int Pages);
