using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

// Response shapes for each pipeline stage. The JSON schemas below are sent as structured-output formats,
// so the model's reply is guaranteed to deserialise into these records.

// ---- Stage 1: fingerprint the physical shirt --------------------------------------------------------

public sealed record FingerprintResult(
    string Summary,
    KitIdentification Kit,
    List<FingerprintFeature> Features,
    string PhotographyGaps,
    FrontLandmarks? FrontLandmarks = null);
