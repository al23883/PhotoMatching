namespace Veriworn.Services.Vision;

/// <summary>Where the fixed printed elements are on the best front reference photo (boxes in thousandths).</summary>
public sealed record FrontLandmarks(int ReferencePhoto, List<int> ManufacturerLogo, List<int> Crest, List<int> Sponsor);
