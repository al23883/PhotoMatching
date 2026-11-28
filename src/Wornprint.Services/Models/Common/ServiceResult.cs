namespace Wornprint.Services.Models.Common;

/// <summary>The outcome of a service call that returns nothing on success (sent as 204 No Content).</summary>
public sealed class ServiceResult
{
    private ServiceResult(ServiceError? error) => Error = error;

    public ServiceError? Error { get; }
    public bool Succeeded => Error is null;

    public static ServiceResult Success() => new(null);

    public static implicit operator ServiceResult(ServiceError error) => new(error);
}
