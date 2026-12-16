namespace Wornprint.Core.Grading;

/// <summary>
/// What the customer bought: full authentication (a graded shirt), the quick opinion (written opinion only), or a
/// signature-only check (the signature is graded; the shirt itself isn't).
/// </summary>
public enum ReportService { Full, QuickOpinion, SignatureOnly }
