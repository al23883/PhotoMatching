using System.Text.Json.Serialization;
using Wornprint.Core;

namespace Wornprint.Core.Domain;

/// <summary>
/// The only areas the grading rules compare (spec section 3). Every area but <see cref="KitDesign"/> is unique (it can
/// identify one individual shirt); <see cref="FabricPattern"/> only when the pattern varies shirt to shirt, and
/// <see cref="MudAndStains"/> only on unwashed shirts. <see cref="NotCompared"/> holds details outside the list
/// (creases, collar wear...): they are shown to the examiner but never count towards or against a grade.
/// </summary>
public enum FeatureArea
{
    CrestPlacement, FrontSponsorPlacement, BackSponsorPlacement, SleeveSponsorAndPatchPlacement, NameAndNumberPrint,
    FabricPattern, RipsPullsAndHoles, DamagedOrPeelingPrint, MudAndStains, KitDesign, NotCompared,
}
