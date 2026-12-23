namespace Veriworn.Services.Models.Shirts;

/// <summary>Who the shirt is being checked for. Every field is required to save it; all blank on a shirt it hasn't been filled in for.</summary>
public sealed record ApiShirtCustomer(string? FirstName, string? Surname, string? Email, string? Phone, string? Address);
