using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Libraries;

public sealed record ApiLibrarySummaryResponse(int Id, string Name, LibraryKind Kind, string Location, DateTime? LastIndexedUtc, int ImageCount, int EventCount);
