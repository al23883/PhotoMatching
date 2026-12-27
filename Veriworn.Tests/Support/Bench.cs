using System.Text.Json;
using System.Text.RegularExpressions;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Storage;
using Veriworn.Services.Vision;

namespace Veriworn.Tests.Support;

/// <summary>
/// A company with one shirt (front and back photos), an uploaded library of match photos and a Claude key, ready to analyse.
/// Claude is faked: it finds the shirt in every match photo and agrees with every detail, unless a test sets other answers.
/// </summary>
public sealed class Bench : IAsyncDisposable
{
    public TestSite Site { get; }
    public HttpClient Http { get; private set; } = null!;
    public FakeVision Vision => Site.Vision;
    public int Company { get; private set; }
    public int Shirt { get; private set; }
    public int Library { get; private set; }
    public const string Url = "/api/c/bench";

    /// <summary>What the scan says about a player, unless a test changes it.</summary>
    public static readonly ScanSighting Player = new("centre", "white shirt", "11", "GRAY", "Front", 4, "Yes", "Yes",
        [200, 100, 600, 800], [350, 250, 40, 30], [600, 250, 50, 60], [380, 420, 250, 90], "Short");

    private static readonly MatchContext Context = new("Leeds v Bayern", "", "Paris", "", "dry", "");

    private Bench(TestSite site) => Site = site;

    /// <param name="photos">The match photos: the game each is from (null: not known) and its caption.</param>
    public static async Task<Bench> OpenAsync(Dictionary<string, string>? settings = null, params (string? Game, string Caption)[] photos)
    {
        var b = new Bench(new TestSite { Settings = settings ?? [] });
        var http = b.Site.Browser();
        using (var db = b.Site.Data.Open())
        {
            var company = new Company { Name = "Bench", Slug = "bench" };
            db.Add(company);
            await db.SaveChangesAsync();
            b.Company = company.Id;
            var files = new FileStore(db);
            var shirt = new Shirt { CompanyId = b.Company, Title = "Leeds 1975", Notes = "a tear by the crest", PatternVaries = true };
            var library = new ImageLibrary { CompanyId = b.Company, Name = "Match photos", Kind = LibraryKind.Uploaded };
            db.AddRange(shirt, library);
            await db.SaveChangesAsync();
            (b.Shirt, b.Library) = (shirt.Id, library.Id);
            byte shade = 20;
            foreach (var view in new[] { ShirtView.Front, ShirtView.Back })
            {
                var f = await files.SaveAsync(TestPhoto.Jpeg(1200, 1200, shade += 30), $"{view}.jpg", "image/jpeg", StoredFileKind.ShirtPhoto, b.Company, shirt.Id);
                db.Add(new ShirtImage { ShirtId = shirt.Id, FileId = f.Id, OriginalFileName = $"{view}.jpg", View = view, Notes = view == ShirtView.Back ? "after washing" : null });
            }
            await db.SaveChangesAsync();
        }
        foreach (var (game, caption) in photos) await b.AddPhotoAsync(game, caption);
        await b.Site.AddUserAsync("bench@test.local", companies: (b.Company, CompanyRole.CompanyAdmin));
        b.Http = await b.Site.SignInAsync("bench@test.local");
        await b.Http.PutJsonAsync($"{Url}/settings/claude-key", new { apiKey = "sk-ant-test-0000000000000000WXYZ" });
        b.SetAnswers();
        return b;
    }

    private byte next = 100;

    public async Task<int> AddPhotoAsync(string? game, string caption, ShirtView? view = null)
    {
        using var db = Site.Data.Open();
        var f = await new FileStore(db).SaveAsync(TestPhoto.Jpeg(1200, 1200, next += 7), $"{caption}.jpg", "image/jpeg", StoredFileKind.LibraryPhoto, Company, libraryId: Library);
        var image = new SourceImage { LibraryId = Library, ExternalKey = $"{game}/{caption}.jpg", FileId = f.Id, ContentHash = $"hash{next}", EventName = game, Caption = caption, View = view,
            EventDate = game is null ? null : new DateOnly(1975, 5, 28) };
        db.Add(image);
        await db.SaveChangesAsync();
        return image.Id;
    }

    /// <summary>True when any text of a request says this.</summary>
    public static bool Says(IReadOnlyList<VisionPart> parts, string text) => parts.Any(p => p.Text?.Contains(text) == true);

    /// <summary>The numbers of the shirt's details a request lists.</summary>
    public static List<int> Listed(IReadOnlyList<VisionPart> parts) =>
        [.. Regex.Matches(parts[0].Text!, @"^#(\d+) \[", RegexOptions.Multiline).Select(m => int.Parse(m.Groups[1].Value))];

    public static ScanResult Scan(params ScanSighting[] players) => new("Good", Context, [.. players]);

    public static CompareResult Compare(IReadOnlyList<VisionPart> parts, string result = "Consistent", string certainty = "High") =>
        new("Yes", "Short", "Short", "front on", [.. Listed(parts).Select(id => new CompareFinding(id, result, certainty, $"detail {id} seen", [400, 400, 100, 100], "match"))],
            [new("MudOrStain", "hem", "another mark")], "Looks the same.", "High");

    public static FingerprintFeature Detail(string category, List<int> box, string? area = null, int photo = 1, string permanence = "Permanent") =>
        new(category, permanence, "chest", $"{category} detail", 5, ["Front"], photo, box, area);

    public static FingerprintResult Fingerprint(params FingerprintFeature[] details) =>
        new("A white shirt.", new("Leeds", "1974/75", "unknown", "Admiral", "11", "Gray", "Short"), [.. details], "the left cuff",
            new(1, [350, 250, 40, 30], [600, 250, 50, 60], [380, 420, 250, 90]));

    private void SetAnswers()
    {
        Vision.Answers["fingerprint"] = _ => Fingerprint(Detail("DamageOrRepair", [600, 330, 60, 60]), Detail("MudOrStain", [400, 700, 80, 80]),
            Detail("PatternAlignment", [610, 260, 50, 50]), Detail("LetteringDefect", [420, 440, 60, 40]), Detail("BadgeOrCrest", [600, 250, 50, 60]));
        Vision.Answers["scan"] = _ => Scan(Player);
        Vision.Answers["compare"] = parts => Compare(parts);
        Vision.Answers["prescreen"] = _ => new PrescreenResult("Likely", "same pattern");
        Vision.Answers["locate"] = _ => new LocateResult([350, 250, 40, 30], [600, 250, 50, 60], [380, 420, 250, 90]);
        Vision.Answers["finecheck"] = parts => new FineCheckResult([.. Listed(parts).Select(id => new FineCheckFinding(id, "Same", "High", "touches the S.", "touches the S."))], "The same.");
        Vision.Answers["report"] = _ => new ReportResult("Matched", "It matches.", [new("Final", "Strong", "why", [], [])], [], []);
    }

    public int Asked(string stage) => Vision.Requests.Count(r => r.Stage == stage);

    /// <summary>Starts an analysis and waits for it to end.</summary>
    public async Task<JsonElement> RunAsync(object? options = null)
    {
        var body = JsonSerializer.SerializeToNode(options ?? new { })!.AsObject();
        body["shirtId"] = Shirt;
        body["libraryId"] = Library;
        return await EndOfAsync((await Http.PostJsonAsync($"{Url}/runs", body)).Int("id"));
    }

    public async Task<JsonElement> EndOfAsync(int run)
    {
        for (var i = 0; i < 600; i++)
        {
            var now = await Http.GetJsonAsync($"{Url}/runs/{run}");
            if (now.Str("status") is "Completed" or "Failed") return now;
            await Task.Delay(50);
        }
        throw new TimeoutException($"Run {run} never ended.");
    }

    public async ValueTask DisposeAsync() => await Site.DisposeAsync();
}
