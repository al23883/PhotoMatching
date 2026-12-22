namespace Veriworn.Core.Enum;

/// <summary>
/// What someone did in the web app that the API would not otherwise know about: opening a step of the setup, and the
/// documents, which are made as PDFs in the browser.
/// </summary>
public enum ShirtActivity { StepOpened, ReportDownloaded, CertificateDownloaded }
