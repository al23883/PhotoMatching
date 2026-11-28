using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Libraries;

public sealed record ApiCreateLibraryRequest(string Name, LibraryKind Kind, string Location);
