using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Libraries;

public sealed record ApiCreateLibraryRequest(string Name, LibraryKind Kind, string Location);
