namespace Wornprint.Services.Models.Reports;

/// <summary>The link where a matched photo can be seen online.</summary>
public sealed record ApiReportPhotoLink(int SourceImageId, string? Url);
