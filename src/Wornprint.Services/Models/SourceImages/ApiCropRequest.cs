namespace Wornprint.Services.Models.SourceImages;

/// <summary>A close-up for the report. Kind: source (match photo) or shirt (reference photo); Box: x,y,w,h in thousandths; Mode: natural (default), enhanced or negative.</summary>
public sealed record ApiCropRequest(string? Kind, int Id, string? Box, string? Mode);
