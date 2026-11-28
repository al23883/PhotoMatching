namespace Wornprint.Services.Models.Admin;

/// <summary>A user on the admin users list, with their activity.</summary>
public sealed record ApiAdminUserResponse(
    string Id,
    string? Email,
    string? DisplayName,
    bool IsAdmin,
    bool IsLocked,
    DateTimeOffset? LockoutEnd,
    int AccessFailedCount,
    int Shirts,
    int Libraries,
    int Runs,
    long Tokens,
    DateTime? LastActiveUtc,
    List<ApiAdminUserCompanyResponse> Companies);
