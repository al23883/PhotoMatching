using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.SourceImages;

public sealed record ApiSourceImageResponse(int Id, string ExternalKey, string? EventName, DateOnly? EventDate, string? Caption, ShirtView? View);
