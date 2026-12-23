using System.Text.RegularExpressions;
using Veriworn.Core.Enum;

namespace Veriworn.Services.Grading;

/// <summary>
/// The report of spec section 5, as data: the same fields, the same order and the same wording every time. Every
/// piece of text is fixed wording with placeholders filled in; nothing here is written freely, by a person or the AI.
/// </summary>
public sealed record GradingReport(
    // Page 1
    string? Grade,
    string? GradeName,
    bool? Passed,
    IReadOnlyList<ReportField> Summary,
    string Sentence,
    string? SignatureLine,
    IReadOnlyList<string> KeyEvidence,
    // Page 2
    EvidenceKind EvidenceKind,
    string EvidenceIntro,
    IReadOnlyList<EvidencePhoto> Evidence,
    // Page 3
    IReadOnlyList<string> ProvenanceNotes,
    IReadOnlyList<string> KnownDifferences,
    IReadOnlyList<string> HowItWorks,
    // Cost tracking (spec section 7)
    int ImagesAnalysed,
    int ImagesLicensed,
    // The kind of report, and the line shown in the grade box: "Grade 10★ · Signature: Authentic", kept separate.
    ReportService Kind = ReportService.Full,
    string? Headline = null,
    string? Signature = null,
    // Page 2 lists each photo's link instead of showing the photos (the shirt's report setting).
    bool PhotosAsLinks = false,
    // The grade box: the short line under the grade's name ("Photo-matched in 3 images · Unwashed").
    string? GradeSummary = null,
    // A signature-only check: the grade shown is the signature's (AUTHENTIC, "Signature grade"), not the shirt's.
    bool SignatureGrade = false,
    // The physical inspection as recorded, one row per check (evidence page).
    IReadOnlyList<InspectionCheck>? Inspection = null,
    // The shirt's main photo, shown on page 1 and the certificate.
    int? ShirtImageId = null,
    // Graded by hand: no match photos were searched and the authenticator set the grade.
    bool Manual = false,
    // The photos and links the examiner added to a shirt graded by hand (evidence page).
    IReadOnlyList<ManualEvidence>? ManualEvidence = null,
    // The examiner's reason in full, a paragraph each, when it is too long for page 1 (evidence page).
    IReadOnlyList<string>? ManualReason = null);
