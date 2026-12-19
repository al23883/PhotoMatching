namespace Wornprint.Services.Models.Auth;

public sealed record ApiChangePasswordRequest(string CurrentPassword, string NewPassword);
