using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

public sealed record CompareFinding(int FeatureNumber, string Result, string Certainty, string Observation, List<int>? Box = null);
