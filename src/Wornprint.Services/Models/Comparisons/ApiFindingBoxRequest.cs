namespace Wornprint.Services.Models.Comparisons;

/// <summary>
/// A circle moved or resized by hand on the report. Side "match": where the feature is on the compared match photo
/// (that photo's finding). Side "shirt": where the feature is on the shirt's own reference photo (the feature itself,
/// so every report for the shirt follows). Box: [x, y, w, h] in thousandths of the whole photo.
/// </summary>
public sealed record ApiFindingBoxRequest(string Side, int[] Box);
