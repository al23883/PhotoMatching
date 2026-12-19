using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.SourceImages;

/// <summary>The side of the shirt a match photo shows; null clears it.</summary>
public sealed record ApiSetSourceImageViewRequest(ShirtView? View);
