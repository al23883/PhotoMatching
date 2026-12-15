namespace Wornprint.Services.Models.Data;

/// <summary>Start the spider: from the checkpoint (default) or from scratch, optionally stopping after MaxPages product pages.</summary>
public sealed record ApiStartSpiderRequest(bool FromScratch = false, int? MaxPages = null);
