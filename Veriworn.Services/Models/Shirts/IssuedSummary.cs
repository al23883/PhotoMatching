namespace Veriworn.Services.Models.Shirts;

/// <summary>A shirt's report as last issued: its reference and headline ("10★ Iconic").</summary>
public sealed record IssuedSummary(int ShirtId, string Reference, string? Headline);
