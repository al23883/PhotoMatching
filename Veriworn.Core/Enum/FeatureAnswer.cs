namespace Veriworn.Core.Enum;

/// <summary>
/// The answer for one compared feature. The grading spec (section 4) counts only Match and NoMatch. CantSee (shown as
/// "Unverifiable") and Partial (looks alike but isn't certain; only an examiner can give it) count neither way.
/// </summary>
public enum FeatureAnswer { Match, NoMatch, CantSee, Partial }
