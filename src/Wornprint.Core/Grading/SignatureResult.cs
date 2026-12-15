using Wornprint.Core.Matching;

namespace Wornprint.Core.Grading;

/// <summary>Signature results (spec section 1, signature add-on). Kept entirely separate from the shirt grade.</summary>
public enum SignatureResult { NoSignature, NotChecked, AuthenticPhotoMatched, Authentic, Inconclusive, NotAuthentic }
