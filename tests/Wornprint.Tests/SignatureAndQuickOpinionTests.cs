using Wornprint.Core.Domain;
using Wornprint.Core.Grading;
using Wornprint.Core.Matching;

namespace Wornprint.Tests;

/// <summary>Spec section 1: the signature add-on and the quick opinion.</summary>
public class SignatureAndQuickOpinionTests
{
    private static Shirt Shirt() => new() { Id = 1, Title = "Saka", PlayerName = "Bukayo Saka", Season = "2023/24", Club = "Arsenal" };

    private static GradingAnswers Graded() => new()
    {
        PreChecks = Enum.GetValues<PreCheck>().ToDictionary(p => p, _ => YesNoCantTell.Yes),
        Washed = false, Wear = WearEvidence.ClearMatchWear, PlayerSpec = YesNoCantTell.Yes, Genuine = YesNoCantTell.Yes,
        ProvenanceDocuments = [ProvenanceDocument.Letter], ProvenanceFitsEvidence = YesNoCantTell.Yes,
        Size = "M", GameKnown = false, Competition = "Premier League", Signed = false,
    };

    private static GradingReport Build(GradingAnswers a) =>
        GradingReportBuilder.Build(new GradingReportInput(Shirt(), a, GradeEngine.Evaluate(a, []), [], [],
            new Dictionary<int, ShirtFeature>(), 0, "TM-000055", "Sam Jones, Head of Authentication", new DateTime(2026, 12, 10), null));

    private static string Field(GradingReport r, string label) => r.Summary.Single(f => f.Label == label).Value;

    [Theory]
    [InlineData(SignatureResult.AuthenticPhotoMatched)]
    [InlineData(SignatureResult.Authentic)]
    [InlineData(SignatureResult.Inconclusive)]
    [InlineData(SignatureResult.NotAuthentic)]
    public void A_signature_never_changes_the_grade(SignatureResult result)
    {
        var plain = GradeEngine.Evaluate(Graded(), []);
        var signed = GradeEngine.Evaluate(Graded() with { Signed = true, SignatureAddOn = true, SignatureResult = result, SignatureAuthenticator = "Jo Lee" }, []);
        Assert.Equal(plain.Grade, signed.Grade);
    }

    [Fact]
    public void The_signature_result_sits_beside_the_grade_with_its_own_line()
    {
        var r = Build(Graded() with { Signed = true, SignatureAddOn = true, SignatureResult = SignatureResult.Authentic, SignatureAuthenticator = "Jo Lee, Signature Authenticator" });
        Assert.Equal("8 Issued · Signature: Authentic", r.Headline);
        Assert.Equal("Authentic", r.Signature);
        Assert.Equal("Signed, Authentic", Field(r, "Autograph"));
        Assert.Equal("The signature has been graded Authentic by Jo Lee, Signature Authenticator.", r.SignatureLine);
        Assert.Equal("Sam Jones, Head of Authentication. Signature: Jo Lee, Signature Authenticator", Field(r, "Authenticated by"));
    }

    [Fact]
    public void A_signature_without_the_add_on_is_not_checked()
    {
        var r = Build(Graded() with { Signed = true, SignatureResult = SignatureResult.Authentic });
        Assert.Equal("Signed, not checked", Field(r, "Autograph"));
        Assert.Equal("This shirt carries a signature, which was not authenticated.", r.SignatureLine);
        // Only a signature that passed gets a badge beside the grade.
        Assert.Equal("8 Issued", r.Headline);
        Assert.Equal("Sam Jones, Head of Authentication", Field(r, "Authenticated by"));
    }

    [Fact]
    public void An_unsigned_shirt_shows_no_signature_line()
    {
        var r = Build(Graded());
        Assert.Equal("Not signed", Field(r, "Autograph"));
        Assert.Null(r.SignatureLine);
        Assert.Equal("8 Issued", r.Headline);
    }

    [Fact]
    public void A_bought_signature_check_needs_a_result_and_a_named_authenticator()
    {
        Assert.Equal(["Signature result", "Signature authenticator's name"], SignatureCheck.Missing(Graded() with { Signed = true, SignatureAddOn = true }));
        Assert.Empty(SignatureCheck.Missing(Graded() with { Signed = true, SignatureAddOn = true, SignatureResult = SignatureResult.Inconclusive, SignatureAuthenticator = "Jo Lee" }));
        Assert.Empty(SignatureCheck.Missing(Graded() with { Signed = true }));
    }

    [Fact]
    public void A_not_authentic_signature_means_the_shirt_is_never_described_as_signed()
    {
        var a = Graded() with { Signed = true, SignatureAddOn = true, SignatureResult = SignatureResult.NotAuthentic, SignatureAuthenticator = "Jo Lee" };
        Assert.False(SignatureCheck.MayBeDescribedAsSigned(a));
        var r = Build(a);
        Assert.DoesNotContain(new[] { r.Sentence, r.Headline! }.Concat(r.KeyEvidence), t => t.Contains("signed shirt", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void A_quick_opinion_gives_no_grade_no_photos_and_a_fixed_opinion()
    {
        var a = new GradingAnswers { Service = ReportService.QuickOpinion, QuickOpinion = QuickOpinionResult.ConsistentWithPlayerSpec, Size = "M", Signed = false };
        var outcome = GradeEngine.Evaluate(a, []);
        Assert.Null(outcome.Grade);
        Assert.Empty(outcome.Missing);
        Assert.False(outcome.NeedsReview);

        var r = Build(a);
        Assert.Equal(ReportService.QuickOpinion, r.Kind);
        Assert.Null(r.Grade);
        Assert.Null(r.Passed);
        Assert.Equal("Quick opinion: Consistent with player spec", r.Headline);
        Assert.Equal("Your shirt is consistent with the player-spec version for Bukayo Saka, 2023/24.", r.Sentence);
        Assert.Equal(["Service", "Opinion", "Grade"], r.Summary.Take(3).Select(f => f.Label));
        Assert.Equal("Not graded (quick opinion)", Field(r, "Grade"));
        Assert.Empty(r.Evidence);
        Assert.Equal(0, r.ImagesAnalysed);
        Assert.Equal(0, r.ImagesLicensed);
        Assert.All(r.Summary, f => Assert.False(string.IsNullOrWhiteSpace(f.Value)));
    }

    [Fact]
    public void A_quick_opinion_with_concerns_lists_them()
    {
        var a = new GradingAnswers
        {
            Service = ReportService.QuickOpinion, QuickOpinion = QuickOpinionResult.ConcernsFound,
            QuickOpinionConcerns = ["the reference shirt's sponsor is the replica heat-press version", "collar tag is a 2022 design"],
        };
        var r = Build(a);
        Assert.StartsWith("Concerns were found", r.Sentence);
        Assert.Equal(["Your shirt's sponsor is the replica heat-press version.", "Collar tag is a 2022 design."], r.KeyEvidence);
        Assert.All(r.KeyEvidence.Concat(r.KnownDifferences).Concat(r.HowItWorks).Append(r.Sentence),
            t => Assert.Empty(GradingReportBuilder.WritingProblems(t)));
    }

    [Fact]
    public void A_quick_opinion_without_an_answer_is_not_ready() =>
        Assert.Equal(["Quick opinion", "Size on the label", "Signed or not signed"], GradeEngine.Evaluate(new GradingAnswers { Service = ReportService.QuickOpinion }, []).Missing);
}
