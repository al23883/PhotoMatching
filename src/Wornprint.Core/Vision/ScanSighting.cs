using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

public sealed record ScanSighting(
    string PositionInFrame, string KitDescription, string SquadNumber, string NameOnBack,
    string ViewAngle, int Visibility, string KitMatchesTarget, string IdentityMatchesTarget, List<int>? ShirtBox = null,
    List<int>? LogoBox = null, List<int>? CrestBox = null, List<int>? SponsorBox = null, string? SleeveLength = null);
