using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Libraries;

public sealed record ApiLibrarySummaryResponse(int Id, string Name, LibraryKind Kind, string Location, DateTime? LastIndexedUtc, int ImageCount, int EventCount);
