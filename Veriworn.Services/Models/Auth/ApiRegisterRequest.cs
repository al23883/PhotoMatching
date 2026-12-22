namespace Veriworn.Services.Models.Auth;

/// <summary>The first account's details. CompanyName: the company the new user starts in (they become its Company Admin); defaults to their name.</summary>
public sealed record ApiRegisterRequest(string Email, string Password, string? DisplayName, string? CompanyName = null);
