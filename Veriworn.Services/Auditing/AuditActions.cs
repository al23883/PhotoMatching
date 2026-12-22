namespace Veriworn.Services.Auditing;

/// <summary>The wording of actions that code looks for in the log again, so it can't drift.</summary>
public static class AuditActions
{
    public const string ShirtGraded = "Shirt graded";
    public const string CertificateIssued = "COA issued";
    public const string PageViewed = "Page viewed";
    public const string CertificateDownloadedAgain = "COA downloaded again";
}
