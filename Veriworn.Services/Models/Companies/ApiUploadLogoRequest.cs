using Microsoft.AspNetCore.Http;

namespace Veriworn.Services.Models.Companies;

public sealed record ApiUploadLogoRequest(IFormFile? File);
