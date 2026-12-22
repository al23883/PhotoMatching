using Veriworn.Services.Models.Audit;

namespace Veriworn.Services.Interfaces;

/// <summary>Records, for the audit log, what someone did with a shirt that happens only in the web app.</summary>
public interface IShirtActivityService
{
    Task<ServiceResult> RecordAsync(int shirtId, ApiShirtActivityRequest request);
}
