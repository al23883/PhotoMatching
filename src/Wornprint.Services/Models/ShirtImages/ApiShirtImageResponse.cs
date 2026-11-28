using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.ShirtImages;

public sealed record ApiShirtImageResponse(int Id, ShirtView View, bool IsDefault, string? Notes, string OriginalFileName);
