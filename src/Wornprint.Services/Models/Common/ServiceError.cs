namespace Wornprint.Services.Models.Common;

/// <summary>A failed service call: what kind of failure, and an optional message for the user.</summary>
public sealed record ServiceError(ServiceErrorKind Kind, string? Message = null)
{
    public static ServiceError NotFound(string? message = null) => new(ServiceErrorKind.NotFound, message);
    public static ServiceError BadRequest(string message) => new(ServiceErrorKind.BadRequest, message);
    public static ServiceError Forbidden() => new(ServiceErrorKind.Forbidden);
    public static ServiceError Unauthorized() => new(ServiceErrorKind.Unauthorized);
    public static ServiceError Problem(string message) => new(ServiceErrorKind.Problem, message);

    /// <summary>For actions that need a current company when the user belongs to none.</summary>
    public static ServiceError NoCompany() =>
        BadRequest("You don't belong to a company yet. Create one, or ask a company admin to add you.");
}
