namespace Veriworn.Services.Vision;

public sealed record FineCheckResult(List<FineCheckFinding> Findings, string Summary);
