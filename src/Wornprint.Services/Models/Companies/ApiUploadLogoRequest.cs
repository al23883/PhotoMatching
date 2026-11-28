using Microsoft.AspNetCore.Http;

namespace Wornprint.Services.Models.Companies;

public sealed record ApiUploadLogoRequest(IFormFile? File);
