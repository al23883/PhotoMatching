using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

/// <param name="Result">Same, Different or CantTell.</param>
/// <param name="ReferencePoint">The exact point on the reference: which band or shape touches which part of which letter or outline.</param>
/// <param name="MatchPoint">The same band or shape on the match shirt, described the same way.</param>
public sealed record FineCheckFinding(int FeatureNumber, string Result, string Certainty, string ReferencePoint, string MatchPoint);
