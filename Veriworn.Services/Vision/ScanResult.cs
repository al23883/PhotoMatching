namespace Veriworn.Services.Vision;

// ---- Stage 2: scan a match photo for candidate sightings -------------------------------------------

public sealed record ScanResult(string ImageQuality, MatchContext Context, List<ScanSighting> Sightings);
