namespace Wornprint.Services.Models.Reports;

/// <summary>
/// The report's photo setting. PhotosAsLinks: list a link to each matched photo instead of showing the photos.
/// Links: the link entered for each matched photo (by its library image); an empty Url clears it. Null leaves them as they are.
/// </summary>
public sealed record ApiReportOptionsRequest(bool PhotosAsLinks, IReadOnlyList<ApiReportPhotoLink>? Links);

/// <summary>The link where a matched photo can be seen online.</summary>
public sealed record ApiReportPhotoLink(int SourceImageId, string? Url);
