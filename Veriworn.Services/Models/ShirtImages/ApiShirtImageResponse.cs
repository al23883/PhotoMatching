using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.ShirtImages;

public sealed record ApiShirtImageResponse(int Id, ShirtView View, bool IsDefault, string? Notes, string OriginalFileName);
