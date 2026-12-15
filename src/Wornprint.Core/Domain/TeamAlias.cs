namespace Wornprint.Core.Domain;

/// <summary>Another name for a team (<see cref="Team"/>).</summary>
public class TeamAlias : ReferenceAlias
{
    public int TeamId { get; set; }
}
