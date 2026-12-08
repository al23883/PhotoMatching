using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Shirts;

/// <summary>A shirt on the shirts list. CoverImageId: the photo picked as default, otherwise the first one (by view).</summary>
public sealed record ApiShirtSummaryResponse(
    int Id,
    string Title,
    string? Club,
    string? Season,
    string? KitType,
    string? PlayerName,
    string? SquadNumber,
    FingerprintStatus FingerprintStatus,
    int ImageCount,
    int FeatureCount,
    int? CoverImageId,
    bool IsCountry);
