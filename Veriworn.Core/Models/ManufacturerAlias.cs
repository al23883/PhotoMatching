namespace Veriworn.Core.Models;

/// <summary>Another name for a manufacturer (<see cref="Manufacturer"/>).</summary>
public class ManufacturerAlias : ReferenceAlias
{
    public int ManufacturerId { get; set; }
}
