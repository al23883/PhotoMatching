using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace Wornprint.Core.Vision;

public sealed record PreparedImage(string Base64, string MediaType, int Width, int Height);
