using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

// ---- Fine check: the shortlisted photos, side by side with the reference at the same scale ------------

/// <summary>Where the logo, crest and sponsor are on a close-up of the player's shirt (thousandths of that close-up).</summary>
public sealed record LocateResult(List<int> LogoBox, List<int> CrestBox, List<int> SponsorBox);
