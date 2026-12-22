namespace Veriworn.Core.Enum;

/// <summary>How far one game gets under the photo-match rules (spec section 4).</summary>
public enum GameMatchLevel
{
    /// <summary>No photo from the game counts as a match.</summary>
    None,
    /// <summary>1 or 2 photos count as a match (or 3+ without enough different features): grade 10 unwashed, 9 washed.</summary>
    SinglePhoto,
    /// <summary>3 photos the examiner confirmed, or 3 separate matching photos with 4+ different unique features (2+ not mud): grade 10★ unwashed, 9 washed.</summary>
    Full,
    /// <summary>A clear photo from this game contradicts the shirt.</summary>
    Contradicted,
}
