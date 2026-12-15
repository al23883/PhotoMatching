using System.Text.Json.Serialization;
using Wornprint.Core;

namespace Wornprint.Core.Domain;

public enum FeatureCategory
{
    NamePlacement, NumberPlacement, LetteringDefect, BadgeOrCrest, SponsorPrint, SleevePatch,
    PatternAlignment, SeamOrStitching, Crease, MudOrStain, DamageOrRepair, FabricWear, CollarOrCuff, Other,
}
