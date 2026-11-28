using Wornprint.Services.Models.Status;

namespace Wornprint.Services.Interfaces;

/// <summary>How the API is configured.</summary>
public interface IStatusService
{
    ApiStatusResponse Get();
}
