using Veriworn.Core.Models;
using Veriworn.Services.Models.ShirtImages;

namespace Veriworn.Services.Helpers;

public static class ShirtImageMapper
{
    public static ApiShirtImageResponse ToResponse(this ShirtImage i) => new(i.Id, i.View, i.IsDefault, i.Notes, i.OriginalFileName);
}
