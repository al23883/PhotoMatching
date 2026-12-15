using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

public sealed record FingerprintFeature(
    string Category, string Permanence, string Region, string Description,
    int Distinctiveness, List<string> BestViews, int ReferencePhoto, List<int> Box, string? Area = null);
