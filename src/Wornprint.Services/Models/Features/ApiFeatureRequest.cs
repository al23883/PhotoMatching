using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Features;

/// <summary>A shirt feature added or edited by hand.</summary>
public sealed record ApiFeatureRequest(FeatureCategory Category, Permanence Permanence, string Region, string Description,
    int Distinctiveness, string? BestViews, bool UserVerified, bool Disabled, FeatureArea? Area = null);
