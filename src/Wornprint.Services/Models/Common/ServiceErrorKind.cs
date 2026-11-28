namespace Wornprint.Services.Models.Common;

/// <summary>Why a service call didn't succeed. Controllers turn each kind into the matching HTTP status.</summary>
public enum ServiceErrorKind
{
    NotFound,
    BadRequest,
    Forbidden,
    Unauthorized,
    /// <summary>An operation failed for a reason worth showing the user (sent as a 400 problem response).</summary>
    Problem,
}
