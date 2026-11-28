using Wornprint.Services.Models.Lookups;

namespace Wornprint.Services.Interfaces;

/// <summary>Dropdown values for everyone who is signed in.</summary>
public interface ILookupService
{
    Task<ApiLookupsResponse> GetAsync();
}
