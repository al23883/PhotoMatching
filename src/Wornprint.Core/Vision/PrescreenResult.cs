using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

// ---- Economy pre-screen: a quick look at the paired pattern close-ups -------------------------------

public sealed record PrescreenResult(string SameShirt, string Reason);
