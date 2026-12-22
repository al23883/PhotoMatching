using Veriworn.Core.Enum;
using Veriworn.Services.Models.Admin;
using Veriworn.Services.Models.Companies;
using Veriworn.Services.Models.Comparisons;
using Veriworn.Services.Models.Grading;
using Veriworn.Services.Models.Libraries;
using Veriworn.Services.Models.Reports;

namespace Veriworn.Services.Auditing;

/// <summary>Says what came of an action in a few words, from what was asked for and what was sent back.</summary>
public static class AuditWording
{
    /// <summary>The outcome shown in the log, or null when the action says it all.</summary>
    public static string? Outcome(IEnumerable<object?> asked, object? sentBack)
    {
        switch (sentBack)
        {
            case ApiShirtReportResponse { Reference: { } reference } r: return Report(reference, r.Issue);
            case ApiLibraryFilesSavedResponse f: return Photos(f.Saved);
            case List<int> added: return Photos(added.Count);
        }
        foreach (var a in asked)
        {
            switch (a)
            {
                case ApiReviewRequest r: return r.Review.ToString();
                case ApiFindingReviewRequest r: return r.Rejected ? "Rejected" : r.Answer?.ToString();
                case ApiLockUserRequest r: return r.Locked ? "Locked" : "Unlocked";
                case ApiAddMemberRequest r: return $"{r.Email?.Trim()} ({r.Role})";
                case ApiMemberRoleRequest r: return r.Role.ToString();
            }
        }
        return null;
    }

    public static string Report(string reference, int version) => $"{reference} version {version}";

    /// <summary>The grade (or quick opinion) the answers give, or null while there isn't one.</summary>
    public static string? Grade(ApiGradingResponse g)
    {
        if (g.Answers.Service == ReportService.QuickOpinion)
            return g.Answers.QuickOpinion switch
            {
                QuickOpinionResult.ConsistentWithPlayerSpec => "Quick opinion: consistent with player spec",
                QuickOpinionResult.ConcernsFound => "Quick opinion: concerns found",
                _ => null,
            };
        if (g.Result.Passed == false) return "Failed authentication";
        return g.Result.Grade is { } grade ? $"Grade {grade}{(g.Result.GradeName is { } name ? $" ({name})" : "")}" : null;
    }

    private static string Photos(int n) => $"{n} photo{(n == 1 ? "" : "s")}";
}
