using SkiaSharp;
using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

/// <summary>One reference photo's measurements and anything worth fixing about it.</summary>
public sealed record PhotoCheck(int LongEdge, double Sharpness, double Brightness, IReadOnlyList<string> Problems);
