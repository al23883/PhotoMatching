using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

public sealed record KitIdentification(
    string Club, string Season, string KitType, string Manufacturer, string SquadNumber, string NameOnBack, string? SleeveLength = null);
