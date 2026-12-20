using Veriworn.Core.Enum;

namespace Veriworn.Services.Grading;

/// <summary>
/// The signature add-on (spec section 1): its own result, decided by a named signature authenticator, and never
/// part of the shirt grade.
/// </summary>
public static class SignatureCheck
{
    /// <summary>The results a signature authenticator can give.</summary>
    public static bool IsDecision(SignatureResult r) => r is SignatureResult.AuthenticPhotoMatched or SignatureResult.Authentic
        or SignatureResult.Inconclusive or SignatureResult.NotAuthentic;

    /// <summary>A signature that passes: graded Authentic. Anything else gets no signature grade.</summary>
    public static bool Passes(SignatureResult r) => r is SignatureResult.AuthenticPhotoMatched or SignatureResult.Authentic;

    /// <summary>The signature result to report: No signature, Not checked (add-on not bought), or the authenticator's decision.</summary>
    public static SignatureResult Of(GradingAnswers a) =>
        a.Signed != true ? SignatureResult.NoSignature
        : !a.SignatureAddOn && a.Service != ReportService.SignatureOnly ? SignatureResult.NotChecked
        : a.SignatureResult is { } r && IsDecision(r) ? r
        : SignatureResult.NotChecked;

    /// <summary>What still has to be answered before a report with this signature check can be issued.</summary>
    public static IReadOnlyList<string> Missing(GradingAnswers a)
    {
        // A signature-only check is always a signature check.
        if (a.Service == ReportService.SignatureOnly)
        {
            var only = new List<string>();
            if (a.Signed != true) only.Add("Signed (a signature-only check needs a signed shirt)");
            if (a.SignatureResult is not { } sr || !IsDecision(sr)) only.Add("Signature result");
            if (string.IsNullOrWhiteSpace(a.SignatureAuthenticator)) only.Add("Signature authenticator's name");
            return only;
        }
        if (a.Signed != true || !a.SignatureAddOn) return [];
        var list = new List<string>();
        if (a.SignatureResult is not { } r || !IsDecision(r)) list.Add("Signature result");
        if (string.IsNullOrWhiteSpace(a.SignatureAuthenticator)) list.Add("Signature authenticator's name");
        return list;
    }

    /// <summary>A Not authentic signature means the shirt may never be described or listed as signed.</summary>
    public static bool MayBeDescribedAsSigned(GradingAnswers a) => a.Signed == true && Of(a) != SignatureResult.NotAuthentic;
}
