namespace Wornprint.Services.Models.Files;

/// <summary>What a document is, e.g. "Letter from the kit manager". Empty clears it.</summary>
public sealed record ApiUpdateDocumentRequest(string? Description);
