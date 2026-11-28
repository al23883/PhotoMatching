using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Admin;

public sealed record ApiLookupItemRequest(LookupKind Kind, string Value, string? Color1, string? Color2);
