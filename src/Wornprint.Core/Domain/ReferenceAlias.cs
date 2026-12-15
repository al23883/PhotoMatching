namespace Wornprint.Core.Domain;

// ---------------------------------------------------------------------------
// Other names for reference data: how imports, the AI and people write a name that isn't the one we keep
// ("Man Utd" for Manchester United, "GK" for Goalkeeper). Matching a name checks these after the names themselves.
// ---------------------------------------------------------------------------

/// <summary>Another name for a reference value. Each kind of value has its own table, so every alias has a real foreign key.</summary>
public abstract class ReferenceAlias
{
    public int AliasId { get; set; }
    public string Name { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
