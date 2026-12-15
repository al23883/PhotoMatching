using System.Text.RegularExpressions;
using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;

namespace Wornprint.Core.Grading;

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
    bool PhotosAsLinks = false);
