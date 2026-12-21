using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Imaging;
using Veriworn.Services.Matching;

namespace Veriworn.Services.Vision;

/// <summary>
/// Asks for one detail's text to be rewritten to agree with the examiner's answer. Kept small so it costs about a cent:
/// the detail on both shirts, natural and pattern-enhanced, and nothing else.
/// </summary>
public static class FindingRewriteRequest
{
    private const int CropEdge = 700;

    /// <summary>Space kept around the detail, in thousandths of the photo (as in the close-ups on the results page).</summary>
    private const int Margin = 90;

    /// <param name="shirtFileId">The shirt's own photo the detail was recorded on.</param>
    /// <param name="matchFileId">The match photo.</param>
    /// <param name="playerBox">The player's shirt in the match photo, shown when the detail was never placed there.</param>
    public static List<VisionPart> Parts(FeatureFinding finding, ShirtFeature feature, int shirtFileId, int matchFileId, int[]? playerBox)
    {
        var onShirt = Around(Boxes.Parse(feature.RefBox) ?? [0, 0, 1000, 1000]);
        var placed = Boxes.Parse(finding.MatchBox);
        var onMatch = placed is not null ? Around(placed) : playerBox ?? [0, 0, 1000, 1000];
        var decision = FeatureAreas.AnswerOf(finding) switch
        {
            FeatureAnswer.Match => "MATCHES",
            FeatureAnswer.Partial => "PARTLY MATCHES",
            _ => "DOES NOT MATCH",
        };
        return
        [
            VisionPart.FromText($"The detail, as recorded on the shirt: {feature.Description}"),
            VisionPart.FromText("The shirt being checked, close up, then the same close-up pattern-enhanced:"),
            VisionPart.FromCrop(shirtFileId, onShirt, minLongEdge: CropEdge),
            VisionPart.FromCrop(shirtFileId, onShirt, enhanced: true, minLongEdge: CropEdge),
            VisionPart.FromText(placed is not null
                ? "The same place in the match photo, close up, then pattern-enhanced:"
                : "The match photo. The detail was never located in it, so this is the player's whole shirt, then pattern-enhanced:"),
            VisionPart.FromCrop(matchFileId, onMatch, minLongEdge: CropEdge),
            VisionPart.FromCrop(matchFileId, onMatch, enhanced: true, minLongEdge: CropEdge),
            VisionPart.FromText($"An earlier reading of this detail, which may disagree with the examiner: {finding.Observation}"),
            VisionPart.FromText($"The examiner's decision: this detail {decision}."),
        ];
    }

    /// <summary>A square window around a box with some context, kept inside the photo.</summary>
    internal static int[] Around(int[] box)
    {
        var size = Math.Min(1000, Math.Max(box[2], box[3]) + Margin);
        int At(int start, int length) => Math.Clamp(start + length / 2 - size / 2, 0, 1000 - size);
        return [At(box[0], box[2]), At(box[1], box[3]), size, size];
    }
}
