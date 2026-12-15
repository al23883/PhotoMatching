using System.Text.Json.Serialization;
using Wornprint.Core;

namespace Wornprint.Core.Domain;

/// <summary>A player/shirt visible in a source image, found during the scan stage.</summary>
public class Sighting
{
    public int Id { get; set; }
    public int RunId { get; set; }
    [JsonIgnore] public InvestigationRun? Run { get; set; }
    public int SourceImageId { get; set; }
    public SourceImage? SourceImage { get; set; }
    public string PositionInFrame { get; set; } = "";
    public string? KitDescription { get; set; }
    public string? SquadNumber { get; set; }
    public string? NameOnBack { get; set; }
    public string ViewAngle { get; set; } = "";
    public int Visibility { get; set; }
    public string KitMatchesTarget { get; set; } = "";       // Yes / Possibly / No
    public string IdentityMatchesTarget { get; set; } = "";  // Yes / No / NotVisible
    public bool IsCandidate { get; set; }
    /// <summary>Box around the player's shirt in the photo ("x,y,w,h" in 0-1000), used for the close-up.</summary>
    public string? ShirtBox { get; set; }
    /// <summary>JSON <see cref="Vision.LandmarkSet"/>: logo, crest and sponsor boxes on this player's shirt in the photo.</summary>
    public string? LandmarksJson { get; set; }
    /// <summary>Match context read from the photo (teams, venue, scoreboard, weather...).</summary>
    public string? ContextClues { get; set; }
    public string? SleeveLength { get; set; }

    /// <summary>Economy pre-screen verdict (Likely / Possible / Unlikely) and its reason.</summary>
    public string? Prescreen { get; set; }
    public string? PrescreenReason { get; set; }

    [JsonIgnore] public Comparison? Comparison { get; set; }
}
