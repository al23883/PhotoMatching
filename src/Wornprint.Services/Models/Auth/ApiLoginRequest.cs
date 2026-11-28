namespace Wornprint.Services.Models.Auth;

/// <summary>RememberMe keeps the sign-in cookie after the browser closes (14 days, renewed while used); otherwise it ends with the browser session.</summary>
public sealed record ApiLoginRequest(string Email, string Password, bool RememberMe = true);
