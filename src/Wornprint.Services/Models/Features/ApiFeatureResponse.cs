using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Features;

/// <summary>One identifying feature of a shirt.</summary>
public sealed record ApiFeatureResponse(
    int Id,
    int ShirtId,
    FeatureCategory Category,
    Permanence Permanence,
    string Region,
    string Description,
    int Distinctiveness,
    string BestViews,
    bool CreatedByUser,
    bool UserVerified,
    bool Disabled,
    bool Archived,
    int? RefImageId,
    string? RefBox,
    FeatureArea Area);
