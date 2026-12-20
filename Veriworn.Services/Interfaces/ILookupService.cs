using Veriworn.Services.Models.Lookups;

namespace Veriworn.Services.Interfaces;

/// <summary>Dropdown values for everyone who is signed in.</summary>
public interface ILookupService
{
    Task<ApiLookupsResponse> GetAsync();
}
