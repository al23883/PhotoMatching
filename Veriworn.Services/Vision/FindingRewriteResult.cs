namespace Veriworn.Services.Vision;

/// <param name="Text">What can be seen in the photo, worded to agree with the examiner's answer.</param>
/// <param name="Supported">Whether the close-ups clearly show what the examiner decided.</param>
public sealed record FindingRewriteResult(string Text, bool Supported);
