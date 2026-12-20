namespace Veriworn.Services.Models.Companies;

public sealed record ApiUpdateCompanyRequest(string Name, string? LegalName, string? Tagline, string? RegistrationNumber,
    string? Email, string? Phone, string? Website, string? Address, string? PrimaryColor, string? SecondaryColor, string? Slug = null);
