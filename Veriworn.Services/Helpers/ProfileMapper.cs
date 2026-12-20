using System.Linq.Expressions;
using Veriworn.Core.Models;
using Veriworn.Services.Models.Profile;

namespace Veriworn.Services.Helpers;

public static class ProfileMapper
{
    /// <summary>Database projection for a saved signature (the image itself is fetched separately).</summary>
    public static readonly Expression<Func<UserSignature, ApiSignatureResponse>> ToSignature = x => new ApiSignatureResponse(
        x.Id, x.Label, x.SignerName, x.SignerRole, x.IsDefault, x.CreatedUtc);

    public static ApiProfileResponse ToProfile(this AppUser u, List<ApiSignatureResponse> signatures) =>
        new(u.Email, u.DisplayName, u.UseDefaultSignature, signatures);
}
