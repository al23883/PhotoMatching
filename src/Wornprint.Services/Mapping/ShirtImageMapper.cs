using Wornprint.Core.Domain;
using Wornprint.Services.Models.ShirtImages;

namespace Wornprint.Services.Mapping;

public static class ShirtImageMapper
{
    public static ApiShirtImageResponse ToResponse(this ShirtImage i) => new(i.Id, i.View, i.IsDefault, i.Notes, i.OriginalFileName);
}
