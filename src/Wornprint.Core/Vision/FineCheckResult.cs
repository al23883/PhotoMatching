using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

public sealed record FineCheckResult(List<FineCheckFinding> Findings, string Summary);
