using System.Text.Json;
using System.Text.Json.Nodes;
using Anthropic;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Wornprint.Core.Vision;

/// <summary>
/// One piece of a request: text, a stored image (<c>ImageFileId</c>, a <see cref="Domain.StoredFile"/> id), or a full-resolution crop of one (<c>CropBox</c> in
/// thousandths). <c>CacheAfter</c> puts a prompt-cache breakpoint after it.
/// </summary>
public sealed record VisionPart(string? Text = null, int? ImageFileId = null, bool CacheAfter = false, int[]? CropBox = null, bool Enhanced = false, int MinLongEdge = 1400, int? MaxLongEdge = null)
{
    public static VisionPart FromText(string text, bool cacheAfter = false) => new(Text: text, CacheAfter: cacheAfter);
    /// <param name="maxLongEdge">Shrink a whole photo to at most this long edge (null = <see cref="ClaudeOptions.MaxImageEdge"/>).</param>
    public static VisionPart FromImage(int fileId, bool cacheAfter = false, int? maxLongEdge = null) => new(ImageFileId: fileId, CacheAfter: cacheAfter, MaxLongEdge: maxLongEdge);
    public static VisionPart FromCrop(int fileId, int[] box, bool cacheAfter = false, bool enhanced = false, int minLongEdge = 1400) =>
        new(ImageFileId: fileId, CacheAfter: cacheAfter, CropBox: box, Enhanced: enhanced, MinLongEdge: minLongEdge);
}
