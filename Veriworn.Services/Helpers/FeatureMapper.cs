using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Matching;
using Veriworn.Services.Models.Features;

namespace Veriworn.Services.Helpers;

public static class FeatureMapper
{
    public static ApiFeatureResponse ToResponse(this ShirtFeature f) => new(
        f.Id, f.ShirtId, f.Category, f.Permanence, f.Region, f.Description, f.Distinctiveness, f.BestViews,
        f.CreatedByUser, f.UserVerified, f.Disabled, f.Archived, f.RefImageId, f.RefBox, FeatureAreas.Of(f));

    /// <summary>Copies the request onto the feature, trimming text and keeping distinctiveness within 1-5.</summary>
    public static ShirtFeature Apply(this ShirtFeature f, ApiFeatureRequest r)
    {
        f.Category = r.Category; f.Permanence = r.Permanence; f.Region = r.Region.Trim(); f.Description = r.Description.Trim();
        f.Distinctiveness = Math.Clamp(r.Distinctiveness, 1, 5); f.BestViews = r.BestViews ?? ""; f.UserVerified = r.UserVerified; f.Disabled = r.Disabled;
        f.Area = r.Area ?? FeatureAreas.FromCategory(r.Category, f.Region);
        return f;
    }
}
