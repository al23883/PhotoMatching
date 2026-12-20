using Veriworn.Core.Models;

namespace Veriworn.Services.Vision;

public sealed record KitIdentification(
    string Club, string Season, string KitType, string Manufacturer, string SquadNumber, string NameOnBack, string? SleeveLength = null);
