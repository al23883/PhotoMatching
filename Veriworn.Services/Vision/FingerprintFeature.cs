using Veriworn.Core.Enum;
using Veriworn.Services.Imaging;

namespace Veriworn.Services.Vision;

/// <param name="BoxIn">The picture the box is measured in ("ref2", or a zoom such as "zoom-3"; see <see cref="ViewMap"/>).
/// Missing or unknown: the box is on the whole of reference photo <paramref name="ReferencePhoto"/>.</param>
public sealed record FingerprintFeature(
    string Category, string Permanence, string Region, string Description,
    int Distinctiveness, List<string> BestViews, int ReferencePhoto, List<int> Box, string? Area = null, string? BoxIn = null);
