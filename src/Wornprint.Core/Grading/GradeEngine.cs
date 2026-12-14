using Wornprint.Core.Matching;

namespace Wornprint.Core.Grading;

/// <summary>The grading scale: whole numbers 1 to 10, plus 10★ at the top. No half grades.</summary>
public enum Grade { G1 = 1, G2, G3, G4, G5, G6, G7, G8, G9, G10, G10Star }

public static class Grades
{
    public static string Label(Grade g) => g == Grade.G10Star ? "10★" : ((int)g).ToString();

    /// <summary>Passed = 4 to 10★. Not passed = 1 to 3.</summary>
    public static bool Passed(Grade g) => g >= Grade.G4;

    /// <param name="photos">For grade 9: the confirmed match photos it rests on, named instead of the scale's "1–2".</param>
    public static string Name(Grade g, int? photos = null) => g switch
    {
        Grade.G9 when photos > 0 => $"Photo-matched, {photos} photo{(photos == 1 ? "" : "s")}",
        Grade.G10Star => "Photo-matched, unwashed",
        Grade.G10 => "Photo-matched",
        Grade.G9 => "Photo-matched, 1–2 photos",
        Grade.G8 => "Match worn, unwashed",
        Grade.G7 => "Match worn, washed",
        Grade.G6 => "Match issued",
        Grade.G5 => "Player spec",
        Grade.G4 => "Authentic, unconfirmed use",
        Grade.G3 => "Inconsistencies found",
        Grade.G2 => "Major inconsistencies",
        _ => "Not genuine",
    };
}

/// <summary>The photo-match line of the summary box.</summary>
public enum PhotoMatchResult { No, SinglePhoto, ThreePhotos }

/// <summary>
/// The result of grading. <see cref="Grade"/> is null when the shirt can't be graded yet: answers are missing, or the
/// rules don't decide it (genuineness undecided) and it waits for human review.
/// </summary>
public sealed record GradeOutcome(
    Grade? Grade,
    PhotoMatchResult PhotoMatch,
    GameScore? MatchedGame,
    IReadOnlyList<string> Missing,
    IReadOnlyList<string> ReviewReasons,
    IReadOnlyList<string> Caps,
    IReadOnlyList<string> Steps,
    /// <summary>For grade 3: what didn't fit ("season", "game", "player").</summary>
    IReadOnlyList<string> DoesNotFit,
    /// <summary>Other games the shirt is photo-matched to as well (a shirt can be worn in more than one game).</summary>
    IReadOnlyList<GameScore>? AlsoMatched = null)
{
    public bool? Passed => Grade is { } g ? Grades.Passed(g) : null;
    public bool NeedsReview => ReviewReasons.Count > 0;
}

/// <summary>
/// Sets a shirt's grade from the examiner's fixed answers and the photo-match results, exactly as spec section 1 says.
/// The photo-match results come from the examiner's decisions on the results page (photos confirmed or rejected, feature
/// answers, games excluded): the AI only suggests, and every decision changes the grade straight away. Then
/// work down the table from 10★ and give the first grade whose conditions are all met. Grades 1-3 override everything
/// above them. Borderline answers ("Can't tell", Low certainty) never satisfy a condition, so the lower grade is given.
///
///   1   Genuine = No (reproduction, fake, or altered to mislead).
///   2   Two or more details don't fit (pre-check No answers plus inconsistencies found), or the declared game's
///       photos contradict the shirt.
///   3   One detail doesn't fit.
///   10★ Full photo match to one game, unwashed, a mud/stain mark the examiner confirmed lines up in a match photo, no alterations.
///   10  Full photo match to one game, no alterations.
///   9   1 or 2 matching photos from one game (or a full match ruled out of 10/10★ by alterations), nothing contradicting.
///   8   No photo match; unwashed; clear match wear; documented provenance.
///   7   No photo match; washed; signs of wear; documented provenance.
///   6   Player spec; documented provenance linking it to a specific game.
///   5   Player spec.
///   4   Genuine.
///
/// The caps of spec section 1 fall out of the table (they are listed in <see cref="GradeOutcome.Caps"/> for the
/// report): washed => at most 10; fewer than 3 photos => at most 9; no photo match and no documents => at most 5;
/// alterations => not 10★ or 10; a contradiction => at most 3.
///
/// Human review (spec section 8) is flagged for: any pre-check No; more than one qualifying game (not graded);
/// a matched game or date that can't be confirmed; provenance that doesn't fit the evidence; a grade of 1 or 2.
/// A human signs off every report whatever this says.
/// </summary>
public static class GradeEngine
{
    /// <summary>
    /// Whether the seven pre-checks must all be answered before a shirt is graded. Off for now: a person does the
    /// pre-checks at human review, outside the questionnaire. Any pre-check that is answered still counts (a No still
    /// goes to human review and caps the grade).
    /// </summary>
    public const bool PreChecksRequired = false;

    /// <summary>Whether the customer's declared game is this game: the same words, ignoring capitals and extra spaces
    /// (the declared game can be picked from the results or typed in).</summary>
    public static bool SameGame(string? declared, string? game) =>
        !string.IsNullOrWhiteSpace(declared) && !string.IsNullOrWhiteSpace(game) &&
        string.Equals(string.Join(' ', declared.Split(' ', StringSplitOptions.RemoveEmptyEntries)),
                      string.Join(' ', game.Split(' ', StringSplitOptions.RemoveEmptyEntries)), StringComparison.OrdinalIgnoreCase);

    public static GradeOutcome Evaluate(GradingAnswers a, IReadOnlyList<GameScore> games)
    {
        if (a.Service == ReportService.QuickOpinion)
            return new GradeOutcome(null, PhotoMatchResult.No, null, a.QuickOpinion is null ? ["Quick opinion"] : [], [], [],
                ["Quick opinion: a written opinion only, so no grade is given."], []);

        var missing = new List<string>();
        if (PreChecksRequired)
            foreach (var check in Enum.GetValues<PreCheck>())
                if (!a.PreChecks.ContainsKey(check)) missing.Add($"Pre-check: {PreCheckText(check)}");
        if (a.Washed is null) missing.Add("Washed or unwashed");
        if (a.Genuine is null) missing.Add("Genuine shirt with correct details");
        if (a.PlayerSpec is null) missing.Add("Player spec confirmed");
        if (a.Wear is null) missing.Add("Wear seen on the shirt");

        var review = new List<string>();
        var steps = new List<string>();
        var caps = new List<string>();

        var preCheckNo = a.PreChecks.Where(p => p.Value == YesNoCantTell.No).Select(p => p.Key).OrderBy(p => p).ToList();
        foreach (var p in preCheckNo) review.Add($"Pre-check answered No: {PreCheckText(p)}.");
        if (a.ProvenanceFitsEvidence == YesNoCantTell.No) review.Add("The customer's provenance doesn't fit the evidence.");

        // A shirt can be worn in more than one game, so it can be photo-matched to each of them. The grade is set by one:
        // the declared game if it is one of them, otherwise the strongest (highest level, then most photos, then most
        // unique features matching). The others are matched too, and listed with it.
        var qualifying = games.Where(g => g.Level is GameMatchLevel.Full or GameMatchLevel.SinglePhoto)
            .OrderByDescending(g => SameGame(a.DeclaredGame, g.Game) || SameGame(a.DeclaredGame, g.EventName))
            .ThenByDescending(g => g.Level).ThenByDescending(g => g.PhotosCombined).ThenByDescending(g => g.DistinctiveAgreements)
            .ToList();
        var matched = qualifying.FirstOrDefault();
        if (qualifying.Count > 1)
            steps.Add($"Also photo-matched: {string.Join("; ", qualifying.Skip(1).Select(g => g.Game))}. The grade is set by {matched!.Game}.");
        // The captions confirm the game when they name it and give its date. Failing that, the examiner confirms it by
        // declaring this game and entering its date in the questionnaire.
        var declaredDate = DateOnly.TryParseExact(a.DeclaredGameDate, "yyyy-MM-dd", out var dd) ? dd : (DateOnly?)null;
        var examinerConfirmed = matched is not null && declaredDate is not null && SameGame(a.DeclaredGame, matched.Game);
        if (matched is { Confirmed: false } && !examinerConfirmed)
            review.Add($"The game or date of {matched.Game} can't be confirmed from the captions. Declare this game and enter its date in the questionnaire to confirm it.");
        if (matched is { Confirmed: false } && examinerConfirmed)
            steps.Add($"Game and date confirmed by the examiner: {matched.Game}, {declaredDate:d MMMM yyyy}.");

        var photoMatch = matched?.Level switch
        {
            GameMatchLevel.Full => PhotoMatchResult.ThreePhotos,
            GameMatchLevel.SinglePhoto => PhotoMatchResult.SinglePhoto,
            _ => PhotoMatchResult.No,
        };

        var declared = string.IsNullOrWhiteSpace(a.DeclaredGame) ? null : games.FirstOrDefault(g => SameGame(g.Game, a.DeclaredGame));
        // The examiner decides every photo. A photo the AI reads as contradicting the matched (or declared) game that
        // hasn't been decided yet can't be ignored: it waits for a human (spec section 4, no contradictions in any clear photo).
        foreach (var g in new[] { matched, declared }.OfType<GameScore>().Distinct().Where(g => g.AiContradictionsAwaiting > 0))
            review.Add($"{g.AiContradictionsAwaiting} photo(s) from {g.Game} that the AI reads as contradicting the shirt are waiting for your decision (Match or Not a match).");
        var declaredContradicted = declared?.Level == GameMatchLevel.Contradicted;
        var doesNotFit = preCheckNo.Select(FitsWhat).Concat(a.Inconsistencies.Count > 0 ? ["season"] : [])
            .Concat(declaredContradicted ? ["game"] : []).Distinct().ToList();
        var inconsistencies = preCheckNo.Count + a.Inconsistencies.Count;

        // Caps, for the report's "what limits your grade".
        var alterations = a.Alterations.Count > 0;
        var documented = a.ProvenanceDocuments.Count > 0;
        if (alterations) caps.Add("Alterations after the match: cannot score 10★ or 10.");
        if (a.Washed == true) caps.Add("Washed: highest possible grade is 10.");
        if (photoMatch != PhotoMatchResult.ThreePhotos) caps.Add("Fewer than 3 match photos: highest possible grade is 9.");
        if (photoMatch == PhotoMatchResult.No && !documented) caps.Add("No match photo and no documents: highest possible grade is 5.");
        if (inconsistencies > 0 || declaredContradicted) caps.Add("Details don't fit the claimed game, season or player: highest possible grade is 3.");

        Grade? grade = null;
        void Give(Grade g, string why) { grade = g; steps.Add(why); }

        if (missing.Count > 0)
            steps.Add("Not graded: answers are missing.");
        else if (a.Genuine == YesNoCantTell.No)
            Give(Grade.G1, "Grade 1: not genuine (reproduction, fake, or details altered to mislead).");
        else if (declaredContradicted || inconsistencies >= 2)
            Give(Grade.G2, declaredContradicted
                ? $"Grade 2: the match photos from the declared game ({declared!.Game}) contradict the shirt."
                : $"Grade 2: {inconsistencies} details don't fit the claimed season, game or player.");
        else if (inconsistencies == 1)
            Give(Grade.G3, "Grade 3: one detail doesn't fit the claimed season, game or player.");
        else if (matched is { Level: GameMatchLevel.Full } && !alterations && a.Washed == false && matched.MarksLineUp)
            Give(Grade.G10Star, "Grade 10★: full photo match, unwashed, with match marks lining up in a match photo, and no alterations.");
        else if (matched is { Level: GameMatchLevel.Full } && !alterations)
            Give(Grade.G10, a.Washed == true
                ? "Grade 10: full photo match; the shirt has been washed, so 10★ isn't possible."
                : "Grade 10: full photo match; no match marks line up with a match photo, so not 10★.");
        else if (matched is not null)
            Give(Grade.G9, matched.Level == GameMatchLevel.Full
                ? "Grade 9: full photo match, but alterations after the match rule out 10★ and 10."
                : $"Grade 9: {matched.PhotosCombined} matching photo(s) from one game, nothing contradicting, but the 3-photo rule isn't met.");
        else if (a.Washed == false && a.Wear == WearEvidence.ClearMatchWear && documented)
            Give(Grade.G8, "Grade 8: no photo match; unwashed, clear match wear and documented provenance.");
        else if (a.Washed == true && (a.Wear is WearEvidence.SignsOfWear or WearEvidence.ClearMatchWear) && documented)
            Give(Grade.G7, "Grade 7: no photo match; washed, signs of wear and documented provenance.");
        else if (a.PlayerSpec == YesNoCantTell.Yes && documented && a.ProvenanceLinksGame)
            Give(Grade.G6, "Grade 6: player spec, with documented provenance linking it to a specific game.");
        else if (a.PlayerSpec == YesNoCantTell.Yes)
            Give(Grade.G5, documented
                ? "Grade 5: confirmed player spec; the documents don't show match wear or link it to a game."
                : "Grade 5: confirmed player spec; without documents a shirt that isn't photo-matched can't score higher.");
        else if (a.Genuine == YesNoCantTell.Yes)
            Give(Grade.G4, "Grade 4: genuine, but player spec or player use can't be confirmed.");
        else
        {
            steps.Add("Not graded: genuineness couldn't be decided, which the rules don't cover.");
            review.Add("Genuineness couldn't be decided (answered Can't tell).");
        }

        if (grade is Grade.G1 or Grade.G2) review.Add($"A grade of {Grades.Label(grade.Value)} is about to be given.");

        return new GradeOutcome(grade, photoMatch, matched, missing, review, caps, steps, doesNotFit, [.. qualifying.Skip(1)]);
    }

    /// <summary>Which part of the customer's claim a failed pre-check is about, for the grade 3 sentence.</summary>
    private static string FitsWhat(PreCheck p) => p switch
    {
        PreCheck.NameAndNumber => "player",
        PreCheck.SleeveLength => "game",
        _ => "season",
    };

    public static string PreCheckText(PreCheck p) => p switch
    {
        PreCheck.ClubOrCountry => "Shirt matches the declared club or country",
        PreCheck.SeasonAndKit => "Shirt matches the declared season and kit (home, away, third, goalkeeper)",
        PreCheck.ManufacturerAndDesign => "Manufacturer and design are correct for that season",
        PreCheck.SleeveLength => "Sleeve length matches the declared game photos",
        PreCheck.NameAndNumber => "Name and number match the declared player (spelling checked against the shirt itself)",
        PreCheck.CompetitionPatches => "Competition patches are correct for the declared competition and date",
        _ => "Any one-off prints are correct for the date (e.g. commemorative patches, charity logos, special messages)",
    };
}
