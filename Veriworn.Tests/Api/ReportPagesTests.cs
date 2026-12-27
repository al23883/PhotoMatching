using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Grading;
using Veriworn.Services.Models.Reports;
using Veriworn.Services.Storage;
using Veriworn.Tests.Support;

namespace Veriworn.Tests.Api;

/// <summary>Grading, signing and issuing a report, and what the public verify page and site admins then see.</summary>
public sealed class ReportPagesTests
{
    /// <summary>Everything answered, for a shirt photo-matched to the games of its analysis.</summary>
    private static readonly GradingAnswers Full = ManualGradeTests.Answers() with
    {
        Manual = false, ManualGrade = null, ManualReason = null, GameKnown = false, DeclaredGame = null, Washed = false,
        PreChecks = Enum.GetValues<PreCheck>().ToDictionary(p => p, _ => YesNoCantTell.Yes),
        Inspection = [new("Fabric", "Pass", "as expected", true), new(" ", "", null, false), null!],
    };

    private static string Report(Bench b) => $"{Bench.Url}/shirts/{b.Shirt}/report";
    private static Task<JsonElement> GradeAsync(Bench b, GradingAnswers? answers, int? runId = null) =>
        b.Http.PutJsonAsync($"{Bench.Url}/shirts/{b.Shirt}/grading", new { answers, runId, patternVaries = true });
    private static Task<JsonElement> HologramAsync(Bench b, string? location) => b.Http.PutJsonAsync($"{Report(b)}/hologram", new { location });
    private static Task<(int Status, string Message)> RefuseAsync(Bench b, object? body = null) => b.Http.PostAsync($"{Report(b)}/issue", body ?? new { }).RefusedAsync();

    private static async Task<int> SignAsync(Bench b, string? name = "Sam Signer", string? role = "Head of Authentication")
    {
        using var db = b.Site.Data.Open();
        var id = await TwoCompanies.SignatureAsync(db, (await db.Users.SingleAsync(u => u.Email == "bench@test.local")).Id);
        await db.Signatures.Where(s => s.Id == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.SignerName, name).SetProperty(x => x.SignerRole, role));
        return id;
    }

    [Fact]
    public async Task What_is_needed_before_a_report_can_be_issued()
    {
        await using var b = await Bench.OpenAsync();
        Assert.Equal(400, (await b.Http.PutAsync($"{Bench.Url}/shirts/{b.Shirt}/grading", new { runId = 1 }).RefusedAsync()).Status);
        Assert.StartsWith("That run isn't", (await b.Http.PutAsync($"{Bench.Url}/shirts/{b.Shirt}/grading", new { answers = Full, runId = 99 }).RefusedAsync()).Message);
        async Task Says(string why, GradingAnswers answers) { await GradeAsync(b, answers); Assert.Contains(why, (await RefuseAsync(b)).Message); }
        await Says("Answer every grading question", new());
        await Says("Give the quick opinion first", new() { Service = ReportService.QuickOpinion });
        await Says("List the concerns found", new() { Service = ReportService.QuickOpinion, QuickOpinion = QuickOpinionResult.ConcernsFound });
        await Says("Choose the grade (or Fail)", ManualGradeTests.Answers(grade: null));
        await Says("The shirt failed authentication", ManualGradeTests.Answers(grade: null) with { ManualFailed = true });
        await Says("The signature add-on was bought", ManualGradeTests.Answers() with { Signed = true, SignatureAddOn = true });
        var signature = new GradingAnswers { Service = ReportService.SignatureOnly, Size = "M", Signed = true, SignatureAuthenticator = "Jo", SignatureResult = SignatureResult.NotAuthentic };
        await Says("The signature failed", signature);
        await Says("", signature with { SignatureResult = null });
        await GradeAsync(b, ManualGradeTests.Answers());
        Assert.StartsWith("Say where the hologram goes", (await RefuseAsync(b)).Message);
        Assert.False((await HologramAsync(b, " inside the hem ")).GetProperty("hologramMissing").GetBoolean());
        Assert.StartsWith("Add a signature", (await RefuseAsync(b)).Message);
        await SignAsync(b, role: null);
        Assert.Contains("full name and role", (await RefuseAsync(b)).Message);
        Assert.StartsWith("Add a signature", (await RefuseAsync(b, new { signatureId = 999 })).Message);
        // Nothing issued yet, so there is nothing to look at.
        foreach (var what in new[] { "signature", "versions/1", "versions/1/photos/0/match", "versions/1/signature" })
            Assert.Equal(404, (await b.Http.GetAsync($"{Report(b)}/{what}").RefusedAsync()).Status);
        foreach (var no in new[] { b.Http.GetAsync($"{Bench.Url}/shirts/999/report"), b.Http.PostAsync($"{Bench.Url}/shirts/999/report/issue", new { }), b.Http.PutAsync($"{Bench.Url}/shirts/999/report/options", new { }),
            b.Http.PutAsync($"{Bench.Url}/shirts/999/report/hologram", new { }), b.Http.GetAsync($"{Bench.Url}/shirts/999/report/signature"), b.Http.GetAsync($"{Bench.Url}/shirts/999/report/versions/1") })
            Assert.Equal(404, (await no.RefusedAsync()).Status);
    }

    [Fact]
    public async Task The_hologram_can_be_placed_before_anything_is_graded()
    {
        await using var b = await Bench.OpenAsync();
        Assert.Equal("hem", (await HologramAsync(b, "hem")).Str("hologramLocation"));
    }

    [Fact]
    public async Task A_photo_matched_report_is_issued_changed_and_issued_again()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "one"), ("Final", "two"), ("Semi", "three"));
        var run = await b.RunAsync();
        foreach (var c in run.GetProperty("comparisons").EnumerateArray())
            await b.Http.PutJsonAsync($"{Bench.Url}/comparisons/{c.Int("id")}/review", new { review = "Confirmed" });
        var graded = await GradeAsync(b, Full);
        Assert.Equal("10", graded.GetProperty("result").Str("grade"));
        Assert.Equal(1, graded.GetProperty("answers").GetProperty("inspection").GetArrayLength());
        await HologramAsync(b, "inside the hem");
        var signature = await SignAsync(b);

        // Links to the photos, instead of the photos.
        int photo;
        using (var db = b.Site.Data.Open())
        {
            photo = await db.SourceImages.Select(i => i.Id).FirstAsync();
            // One detail was found on the other photo of the shirt.
            var other = await db.ShirtImages.Where(i => i.View == ShirtView.Back).Select(i => i.Id).SingleAsync();
            var one = await db.ShirtFeatures.Select(f => f.Id).FirstAsync();
            await db.ShirtFeatures.Where(f => f.Id == one).ExecuteUpdateAsync(s => s.SetProperty(f => f.RefImageId, other));
        }
        Task<HttpResponseMessage> Options(string? url, int id, bool asLinks = false) => b.Http.PutAsync($"{Report(b)}/options", new { photosAsLinks = asLinks, links = new[] { new { sourceImageId = id, url } } });
        Assert.Equal(400, (await Options("javascript:alert(1)", photo).RefusedAsync()).Status);
        Assert.Equal(404, (await Options("https://a.test/1", 999).RefusedAsync()).Status);
        await (await Options("https://a.test/1", photo, asLinks: true)).ReadAsync();
        await (await b.Http.PutAsync($"{Report(b)}/options", new { photosAsLinks = false })).ReadAsync();

        var issued = await b.Http.PostJsonAsync($"{Report(b)}/issue", new { signatureId = signature, baseUrl = "https://evil.test", reviewNote = "checked" });
        var reference = issued.Str("reference")!;
        Assert.StartsWith("TM-", reference);
        Assert.Equal((1, "Sam Signer", false), (issued.Int("issue"), issued.Str("signerName"), issued.GetProperty("draftDiffersFromIssued").GetBoolean()));
        Assert.DoesNotContain("evil.test", issued.GetRawText());

        // Anyone with the reference can look it up, and see only what is in it.
        var anyone = b.Site.Browser();
        var verify = $"/api/verify/{reference}";
        var seen = (await anyone.GetJsonAsync(verify)).GetProperty("report").Deserialize<GradingReport>(Json.Options)!;
        Assert.Equal(3, seen.Evidence.Count);
        async Task<HttpStatusCode> Photo(string what) => (await anyone.GetAsync($"{verify}/photos/{what}")).StatusCode;
        Assert.Equal(HttpStatusCode.OK, await Photo($"0/shirt?mark={seen.Evidence[0].Marks.Single(m => m.ShirtImageId is not null).Number}"));
        foreach (var ok in new[] { "0/hero", "0/match", "0/shirt", "0/match?part=100,100,500,500" }) Assert.Equal((ok, HttpStatusCode.OK), (ok, await Photo(ok)));
        Assert.Equal(HttpStatusCode.BadRequest, await Photo("0/match?part=900,900,500,500"));
        Assert.Equal(HttpStatusCode.BadRequest, await Photo("0/match?part=x"));
        foreach (var no in new[] { "9/match", "-1/match", "0/other", "0/shirt?mark=99", "0/manual" }) Assert.Equal((no, HttpStatusCode.NotFound), (no, await Photo(no)));
        Assert.Equal("image/png", (await anyone.GetAsync($"{verify}/signature")).Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.NotFound, (await anyone.GetAsync($"{verify}/logo")).StatusCode);
        foreach (var no in new[] { "TM-999999", "!!" })
            foreach (var what in new[] { "", "/logo", "/signature", "/photos/0/hero" })
                Assert.Equal(HttpStatusCode.NotFound, (await anyone.GetAsync($"/api/verify/{Uri.EscapeDataString(no)}{what}")).StatusCode);

        // The company changes its template and the shirt its answers: a new version, the first kept as it was.
        using (var db = b.Site.Data.Open())
            await db.Companies.ExecuteUpdateAsync(s => s.SetProperty(c => c.ReportTemplateJson, """{"shortName":"Benchy","verifyAddress":"partner.test/check/","refPrefix":"bn-"}"""));
        await HologramAsync(b, "on the collar");
        Assert.True((await b.Http.GetJsonAsync(Report(b))).GetProperty("draftDiffersFromIssued").GetBoolean());
        var again = await b.Http.PostJsonAsync($"{Report(b)}/issue", new { });
        Assert.Equal((2, reference), (again.Int("issue"), again.Str("reference")));
        Assert.Contains("https://partner.test/check/", again.GetRawText());
        Assert.Contains("Physically inspected by Benchy", again.GetRawText());
        Assert.Equal(1, (await b.Http.GetJsonAsync($"{Report(b)}/versions/1")).Int("issue"));
        foreach (var what in new[] { "signature", "versions/1/signature", "versions/2/signature", "versions/1/photos/0/hero" }) Assert.Equal((what, HttpStatusCode.OK), (what, (await b.Http.GetAsync($"{Report(b)}/{what}")).StatusCode));
        Assert.Equal(404, (await b.Http.GetAsync($"{Report(b)}/versions/3").RefusedAsync()).Status);

        // Site admins see every version; nobody else does.
        await b.Site.AddUserAsync("root@test.local", admin: true);
        var root = await b.Site.SignInAsync("root@test.local");
        var row = (await root.GetJsonAsync("/api/admin/issued-reports"))[0];
        Assert.Equal((reference, 2, b.Company), (row.Str("reference"), row.GetProperty("versions").GetArrayLength(), row.Int("companyId")));
        Assert.Equal(HttpStatusCode.OK, (await root.GetAsync($"/api/admin/issued-reports/{b.Shirt}/photo")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await root.GetAsync("/api/admin/issued-reports/999/photo")).StatusCode);
        foreach (var what in new[] { "", "/photos/0/hero", "/signature" }) Assert.Equal((what, HttpStatusCode.OK), (what, (await root.GetAsync($"/api/admin/issued-reports/{reference}/versions/1{what}")).StatusCode));
        Assert.Equal(HttpStatusCode.NotFound, (await root.GetAsync($"/api/admin/issued-reports/{reference}/versions/1/logo")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await b.Http.GetAsync($"/api/admin/issued-reports/{reference}/versions/1")).StatusCode);

        // The grade moves with the examiner's decisions, without saving any answers.
        foreach (var c in run.GetProperty("comparisons").EnumerateArray())
            await b.Http.PutJsonAsync($"{Bench.Url}/comparisons/{c.Int("id")}/review", new { review = "Rejected" });
        using (var db = b.Site.Data.Open()) await db.ShirtGradings.ExecuteUpdateAsync(s => s.SetProperty(g => g.AnswersJson, JsonSerializer.Serialize(Full with { NoPhotoMatch = true }, Json.Options)));
        await b.Http.GetJsonAsync($"{Bench.Url}/shirts/{b.Shirt}/grading");
        using (var db = b.Site.Data.Open()) Assert.NotEqual(Grade.Proven, (await db.ShirtGradings.SingleAsync()).Grade);

        // Damaged or missing photos are not found, never an error.
        using (var db = b.Site.Data.Open())
        {
            var damaged = await new FileStore(db).SaveAsync([1, 2, 3], "x.jpg", "image/jpeg", StoredFileKind.ShirtPhoto, b.Company, b.Shirt);
            await db.ShirtImages.ExecuteUpdateAsync(s => s.SetProperty(i => i.FileId, damaged.Id));
            await db.SourceImages.ExecuteUpdateAsync(s => s.SetProperty(i => i.FileId, damaged.Id));
        }
        foreach (var what in new[] { "0/hero", "0/match" }) Assert.Equal((what, HttpStatusCode.NotFound), (what, await Photo(what)));
        using (var db = b.Site.Data.Open()) await db.ShirtImages.ExecuteDeleteAsync();
        foreach (var what in new[] { "0/hero", "0/shirt" }) Assert.Equal((what, HttpStatusCode.NotFound), (what, await Photo(what)));
    }

    [Fact]
    public async Task A_shirt_graded_by_hand_shows_only_the_photos_added_to_it()
    {
        await using var b = await Bench.OpenAsync();
        int added, damaged;
        using (var db = b.Site.Data.Open())
        {
            added = (await new FileStore(db).SaveAsync(TestPhoto.Jpeg(300, 300), "e.jpg", "image/jpeg", StoredFileKind.ReportEvidence, b.Company, b.Shirt)).Id;
            damaged = (await new FileStore(db).SaveAsync([1], "f.jpg", "image/jpeg", StoredFileKind.ReportEvidence, b.Company, b.Shirt)).Id;
        }
        var answers = ManualGradeTests.Answers() with { ManualEvidence = [new(added, null, "with the player"), new(null, "https://a.test/x", null), new(damaged), new()] };
        Assert.StartsWith("One of the photos isn't", (await b.Http.PutAsync($"{Bench.Url}/shirts/{b.Shirt}/grading", new { answers = answers with { ManualEvidence = [new(1)] } }).RefusedAsync()).Message);
        Assert.Equal(400, (await b.Http.PutAsync($"{Bench.Url}/shirts/{b.Shirt}/grading", new { answers = answers with { ManualEvidence = [new(null, "javascript:x")] } }).RefusedAsync()).Status);
        await GradeAsync(b, answers);
        await HologramAsync(b, "hem");
        await SignAsync(b);
        using (var db = b.Site.Data.Open()) await db.Companies.ExecuteUpdateAsync(s => s.SetProperty(c => c.ReportTemplateJson, "{not json"));
        var reference = (await b.Http.PostJsonAsync($"{Report(b)}/issue", new { })).Str("reference");
        var anyone = b.Site.Browser();
        async Task<HttpStatusCode> Photo(string what) => (await anyone.GetAsync($"/api/verify/{reference}/photos/{what}")).StatusCode;
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.NotFound], [await Photo("0/manual"), await Photo("1/manual"), await Photo("2/manual"), await Photo("5/manual")]);
        using (var db = b.Site.Data.Open()) await db.StoredFiles.Where(f => f.Id == added).ExecuteUpdateAsync(s => s.SetProperty(f => f.Kind, StoredFileKind.ShirtDocument));
        Assert.Equal(HttpStatusCode.NotFound, await Photo("0/manual"));
        // A shirt with no photo has no main photo on its report.
        using (var db = b.Site.Data.Open()) await db.ShirtImages.ExecuteDeleteAsync();
        await b.Http.PostJsonAsync($"{Report(b)}/issue", new { });
        Assert.Equal(HttpStatusCode.NotFound, await Photo("0/hero"));
        // The signer's picture has gone.
        using (var db = b.Site.Data.Open()) await db.Set<StoredFileContent>().Where(c => db.Signatures.Any(s => s.FileId == c.FileId)).ExecuteDeleteAsync();
        Assert.Equal(HttpStatusCode.InternalServerError, (await b.Http.PostAsync($"{Report(b)}/issue", new { })).StatusCode);
    }

    [Theory]
    [InlineData(ReportService.QuickOpinion)]
    [InlineData(ReportService.SignatureOnly)]
    public async Task The_other_kinds_of_report(ReportService kind)
    {
        await using var b = await Bench.OpenAsync();
        await SignAsync(b);
        await GradeAsync(b, new GradingAnswers { Service = kind, Size = "M", QuickOpinion = QuickOpinionResult.ConsistentWithPlayerSpec, Signed = true, SignatureResult = SignatureResult.Authentic, SignatureAuthenticator = "Jo" });
        await HologramAsync(b, "hem");
        var issued = await b.Http.PostJsonAsync($"{Report(b)}/issue", new { });
        Assert.Equal((kind == ReportService.SignatureOnly, kind.ToString()), (issued.GetProperty("issued").GetProperty("signatureGrade").GetBoolean(), issued.GetProperty("history")[0].Str("kind")));
        await GradeAsync(b, new GradingAnswers { Service = ReportService.QuickOpinion, QuickOpinion = QuickOpinionResult.ConcernsFound, QuickOpinionConcerns = ["wrong badge"] });
        await GradeAsync(b, new GradingAnswers { Service = ReportService.QuickOpinion });
        await GradeAsync(b, ManualGradeTests.Answers(null) with { ManualFailed = true });
        using var db = b.Site.Data.Open();
        var outcomes = await db.AuditEvents.Where(a => a.Action == "Shirt graded").Select(a => a.Outcome).ToListAsync();
        Assert.Contains("Quick opinion: concerns found", outcomes);
        Assert.Contains("Failed authentication", outcomes);
    }

    [Theory]
    [InlineData("https://a.test/x", "partner.test/v/", "https://partner.test/v/TM-1")]
    [InlineData("https://a.test/x", "ftp://partner.test", "https://a.test/verify/TM-1")]
    [InlineData("nonsense", null, null)]
    public void The_address_on_the_report(string site, string? partner, string? expected) => Assert.Equal(expected, Veriworn.Services.ShirtReportService.VerifyUrl(site, "TM-1", partner));
}
