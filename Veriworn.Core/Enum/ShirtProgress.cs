namespace Veriworn.Core.Enum;

/// <summary>How far a shirt has got, from its details to its issued report. Shown on the shirts list.</summary>
public enum ShirtProgress
{
    NeedsDetails,
    NeedsAnswers,
    NeedsPhotos,
    ReadyToSearch,
    Searching,
    SearchFailed,
    NeedsGrading,
    DidNotPass,
    ReadyToIssue,
    Issued,
}
