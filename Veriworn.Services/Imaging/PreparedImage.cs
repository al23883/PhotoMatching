using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace Veriworn.Services.Imaging;

public sealed record PreparedImage(string Base64, string MediaType, int Width, int Height);
