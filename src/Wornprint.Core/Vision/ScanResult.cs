using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

// ---- Stage 2: scan a match photo for candidate sightings -------------------------------------------

public sealed record ScanResult(string ImageQuality, MatchContext Context, List<ScanSighting> Sightings);
