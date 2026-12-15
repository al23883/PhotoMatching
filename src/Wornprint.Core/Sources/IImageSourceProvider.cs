using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Wornprint.Core.Domain;
using Wornprint.Core.Vision;

namespace Wornprint.Core.Sources;

/// <summary>
/// Where match photos come from. Add an implementation per provider (Getty Images, Shutterstock, a club archive)
/// and register it in DI. The pipeline only ever sees local files plus metadata.
/// </summary>
public interface IImageSourceProvider
{
    LibraryKind Kind { get; }
    IAsyncEnumerable<SourceImageDescriptor> ListAsync(ImageLibrary library, CancellationToken ct);
}
