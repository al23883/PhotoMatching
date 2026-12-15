using Wornprint.Core.Domain;

namespace Wornprint.Core.Matching;

/// <summary>How far one game gets under the photo-match rules (spec section 4).</summary>
public enum GameMatchLevel
{
    /// <summary>No photo from the game counts as a match.</summary>
    None,
    /// <summary>1 or 2 photos count as a match (or 3+ without enough different features): grade 9 territory.</summary>
    SinglePhoto,
    /// <summary>3 separate matching photos, 4+ different unique features (2+ not mud), nothing contradicts: grade 10 / 10★.</summary>
    Full,
    /// <summary>A clear photo from this game contradicts the shirt.</summary>
    Contradicted,
}
