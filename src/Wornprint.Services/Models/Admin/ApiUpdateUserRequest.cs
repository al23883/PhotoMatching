namespace Wornprint.Services.Models.Admin;

public sealed record ApiUpdateUserRequest(string? DisplayName, bool IsAdmin, string? Email = null);
