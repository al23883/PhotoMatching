namespace Veriworn.Services.Vision;

// ---- Stage 4: the written report --------------------------------------------------------------------

public sealed record ReportResult(
    string Headline,
    string Conclusion,
    List<ReportEvent> Events,
    List<string> Caveats,
    List<string> RecommendedNextSteps,
    // Short bullet points for the web view, each with a fuller explanation behind it. Null on older reports.
    List<ReportPoint>? Summary = null);
