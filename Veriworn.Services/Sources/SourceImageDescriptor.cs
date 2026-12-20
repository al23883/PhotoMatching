using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Veriworn.Services.Sources;

/// <summary>An image offered by a source, with whatever event metadata the source knows.</summary>
public sealed record SourceImageDescriptor(
    string ExternalKey, string LocalPath, string? Caption, string? EventName, DateOnly? EventDate, string? Credit);
