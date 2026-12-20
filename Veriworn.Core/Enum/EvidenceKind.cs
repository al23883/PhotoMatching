using System.Text.RegularExpressions;

namespace Veriworn.Core.Enum;

public enum EvidenceKind
{
    /// <summary>Passed and photo-matched: every matching photo.</summary>
    Matches,
    /// <summary>Not passed: up to 3 photos from the claimed game showing why it doesn't match.</summary>
    Contradictions,
    /// <summary>No photos to show (no photo match, or not passed for reasons the photos don't show).</summary>
    None,
}
