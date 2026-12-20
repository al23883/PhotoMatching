using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.SourceImages;

/// <summary>The side of the shirt a match photo shows; null clears it.</summary>
public sealed record ApiSetSourceImageViewRequest(ShirtView? View);
