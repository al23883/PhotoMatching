using Veriworn.Services.Imaging;

namespace Veriworn.Services.Vision;

/// <param name="BoxIn">The picture the box is measured in ("match", "closeup", "feature-#12", "zoom-3"; see <see cref="ViewMap"/>).
/// Missing or unknown: the box is on the whole match photo.</param>
public sealed record CompareFinding(int FeatureNumber, string Result, string Certainty, string Observation, List<int>? Box = null, string? BoxIn = null);
