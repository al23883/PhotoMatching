using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Grading;

namespace Veriworn.Services.Helpers;

/// <summary>Where a shirt has got to and the setup step to carry on from, by the same rules as the setup's step bar.</summary>
public static class ShirtProgressRules
{
    /// <summary>The details the setup asks for before a shirt can move on (the web app's customerDetails.js and shirtDetails.js list the same ones).</summary>
    public static bool DetailsComplete(Shirt s) =>
        new[] { s.CustomerFirstName, s.CustomerSurname, s.CustomerEmail, s.CustomerPhone, s.CustomerAddress,
                s.Club, s.Season, s.KitType, s.Manufacturer, s.SleeveLength, s.PlayerName, s.SquadNumber, s.NameOnBack, s.Notes }
            .All(v => !string.IsNullOrWhiteSpace(v));

    public static ShirtProgress Of(ShirtProgressFacts f)
    {
        // Graded by hand: a search has no part in it.
        var manual = f.Answers.IsManual;
        if (!manual && f.LatestRun is not null and not (RunStatus.Completed or RunStatus.Failed)) return ShirtProgress.Searching;
        if (f.Issued) return ShirtProgress.Issued;
        if (!f.DetailsComplete) return ShirtProgress.NeedsDetails;
        // The answers alone say what is missing and whether the shirt fails; the photos only matter for the grade itself.
        var answers = GradeEngine.Evaluate(f.Answers, []);
        if (answers.Missing.Count > 0) return ShirtProgress.NeedsAnswers;
        if (!f.HasPhotos) return ShirtProgress.NeedsPhotos;
        if (manual) return answers.Failed ? ShirtProgress.DidNotPass : f.HasGrade ? ShirtProgress.ReadyToIssue : ShirtProgress.NeedsGrading;
        if (f.LatestRun is null) return ShirtProgress.ReadyToSearch;
        if (f.LatestRun == RunStatus.Failed) return ShirtProgress.SearchFailed;
        if (answers.Failed) return ShirtProgress.DidNotPass;
        if (!f.GameSettled) return ShirtProgress.NeedsGrading;
        // Only a full authentication gets a grade; the other services are done once their answers are in.
        return f.Answers.Service == ReportService.Full && !f.HasGrade ? ShirtProgress.NeedsGrading : ShirtProgress.ReadyToIssue;
    }

    public static SetupStep NextStep(ShirtProgress progress) => progress switch
    {
        ShirtProgress.NeedsDetails or ShirtProgress.NeedsAnswers => SetupStep.Details,
        ShirtProgress.NeedsPhotos => SetupStep.Photos,
        ShirtProgress.ReadyToSearch => SetupStep.Images,
        ShirtProgress.Searching or ShirtProgress.SearchFailed => SetupStep.Result,
        ShirtProgress.NeedsGrading or ShirtProgress.DidNotPass => SetupStep.Grading,
        _ => SetupStep.Documents,
    };
}
