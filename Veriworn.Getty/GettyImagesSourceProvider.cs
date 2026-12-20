using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Sources;

namespace Veriworn.Getty;

/// <summary>
/// Placeholder for Getty Images. The intended implementation:
///   - library.Location holds a Getty search (e.g. "Arsenal Everton 2024-05-19") or an event id;
///   - call the Getty Images API (api.gettyimages.com/v3/search/images/editorial with the event/date filters and an
///     Api-Key header), page through results and download the largest comp/preview size the licence allows into a
///     local cache folder;
///   - map Getty's caption, event name, date_created and artist into SourceImageDescriptor.
/// Not wired up yet because it needs a Getty API key and licence terms that permit automated analysis.
/// </summary>
public class GettyImagesSourceProvider : IImageSourceProvider
{
    public LibraryKind Kind => LibraryKind.GettyImages;

    public IAsyncEnumerable<SourceImageDescriptor> ListAsync(ImageLibrary library, CancellationToken ct) =>
        throw new NotSupportedException("Getty Images integration is not configured yet. Use a folder library for now.");
}
