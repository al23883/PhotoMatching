using System.IO.Compression;
using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Storage;
using Veriworn.Services.Vision;
using Veriworn.Tests.Support;

namespace Veriworn.Tests.Api;

/// <summary>Shirts, their photos, details and documents.</summary>
public sealed class ShirtPagesTests(TwoCompanies two) : IClassFixture<TwoCompanies>
{
    private const string C = "/api/c/iconic";
    private static object Shirt(string title = "New", string? notes = "a tear") => new { title, club = "Leeds", season = "1974/75", notes };
    private async Task<int> NewShirtAsync() => (await two.Ann.PostJsonAsync($"{C}/shirts", Shirt())).Int("id");
    private async Task<int> NewPhotoAsync(int shirt, string view = "Front", byte shade = 70) =>
        (await (await two.Ann.PostAsync($"{C}/shirts/{shirt}/images", Json.Form([("a.jpg", TestPhoto.Jpeg(600, 400, shade))], ("view", view), ("notes", "n")))).ReadAsync())[0].GetInt32();

    [Fact]
    public async Task A_shirt_from_new_to_deleted()
    {
        Assert.Equal(400, (await two.Ann.PostAsync($"{C}/shirts", Shirt(notes: " ")).RefusedAsync()).Status);
        var id = await NewShirtAsync();
        Assert.Equal(400, (await two.Ann.PutAsync($"{C}/shirts/{id}", Shirt(notes: "")).RefusedAsync()).Status);
        await two.Ann.PutJsonAsync($"{C}/shirts/{id}", Shirt("Renamed"));
        object Customer(string email, string? name = "Pat") => new { firstName = name, surname = "Lee", email, phone = "1", address = "2" };
        Assert.StartsWith("Fill in all", (await two.Ann.PutAsync($"{C}/shirts/{id}/customer", Customer("p@test.local", null)).RefusedAsync()).Message);
        Assert.StartsWith("Enter a valid", (await two.Ann.PutAsync($"{C}/shirts/{id}/customer", Customer("nope")).RefusedAsync()).Message);
        await two.Ann.PutJsonAsync($"{C}/shirts/{id}/customer", Customer("p@test.local"));
        await NewPhotoAsync(id);
        var shirt = await two.Ann.GetJsonAsync($"{C}/shirts/{id}");
        Assert.Equal(("Renamed", "Pat"), (shirt.Str("title"), shirt.GetProperty("customer").Str("firstName")));
        Assert.Contains((await two.Ann.GetJsonAsync($"{C}/shirts")).EnumerateArray(), s => s.Int("id") == two.Iconic.Shirt && s.Str("issuedHeadline") == "Grade 9");
        await (await two.Ann.DeleteAsync($"{C}/shirts/{id}")).ReadAsync();
        using var db = two.Site.Data.Open();
        Assert.False(await db.StoredFiles.AnyAsync(f => f.ShirtId == id));
    }

    [Fact]
    public async Task Details_can_be_added_changed_and_removed()
    {
        var id = await NewShirtAsync();
        object Detail(string what) => new { category = "MudOrStain", permanence = "MatchSpecific", region = "hem", description = what, distinctiveness = 9, bestViews = "Front", userVerified = true, disabled = false };
        var f = (await two.Ann.PostJsonAsync($"{C}/shirts/{id}/features", Detail("a mark"))).Int("id");
        Assert.Equal("another", (await two.Ann.PutJsonAsync($"{C}/features/{f}", Detail("another"))).Str("description"));
        await (await two.Ann.DeleteAsync($"{C}/features/{f}")).ReadAsync();
        Assert.Equal(404, (await two.Ann.PutAsync($"{C}/features/{f}", Detail("x")).RefusedAsync()).Status);
        Assert.Equal(404, (await two.Ann.DeleteAsync($"{C}/features/{f}").RefusedAsync()).Status);
    }

    [Fact]
    public async Task Uploads_are_checked_before_any_is_kept()
    {
        var id = await NewShirtAsync();
        Task<(int, string)> No(string view, params (string, byte[])[] files) => two.Ann.PostAsync($"{C}/shirts/{id}/images", Json.Form(files, ("view", view))).RefusedAsync();
        Assert.StartsWith("view is required", (await No("Nowhere", ("a.jpg", TestPhoto.Jpeg()))).Item2);
        Assert.Equal("a.exe: unsupported file type.", (await No("Front", ("a.exe", TestPhoto.Jpeg()))).Item2);
        Assert.StartsWith("big.jpg is too large", (await No("Front", ("big.jpg", new byte[50 * 1024 * 1024 + 1]))).Item2);
        Assert.StartsWith("b.jpg isn't a photo", (await No("Front", ("a.jpg", TestPhoto.Jpeg()), ("b.jpg", [1, 2]))).Item2);
        Assert.Empty((await two.Ann.GetJsonAsync($"{C}/shirts/{id}")).GetProperty("images").EnumerateArray());
        await NewPhotoAsync(id);
        var gone = await NewPhotoAsync(id, "Back");
        using (var db = two.Site.Data.Open())
        {
            var file = await db.ShirtImages.Where(i => i.Id == gone).Select(i => i.FileId).SingleAsync();
            await db.Set<StoredFileContent>().Where(x => x.FileId == file).ExecuteDeleteAsync();
        }
        var check = await two.Ann.GetJsonAsync($"{C}/shirts/{id}/photo-check");
        Assert.Contains("couldn't be read", check.GetProperty("photos")[1].GetRawText());
        Assert.Equal(404, (await two.Ann.PostAsync($"{C}/shirt-images/{gone}/edit", new { quarterTurns = 1, x = 0, y = 0, w = 1, h = 1 }).RefusedAsync()).Status);
        Assert.Equal(404, (await two.Ann.GetAsync($"{C}/shirt-images/{gone}/file").RefusedAsync()).Status);
        Assert.Equal(404, (await two.Ann.GetAsync($"{C}/crop?kind=shirt&id={gone}&box=0,0,500,500").RefusedAsync()).Status);
    }

    [Fact]
    public async Task A_photo_is_turned_cropped_and_removed()
    {
        var id = await NewShirtAsync();
        var a = await NewPhotoAsync(id);
        var b = await NewPhotoAsync(id, "Back", 200);
        using (var db = two.Site.Data.Open())
        {
            db.AddRange(new ShirtFeature { ShirtId = id, RefImageId = a, RefBox = "100,100,200,200" }, new ShirtFeature { ShirtId = id, RefImageId = a, RefBox = "900,900,50,50" });
            (await db.Shirts.SingleAsync(s => s.Id == id)).LandmarksJson = $$"""{"ImageId":{{a}},"Logo":"200,200,50,50","Crest":"950,200,40,40","Sponsor":null}""";
            await db.SaveChangesAsync();
        }
        var url = $"{C}/shirt-images/{a}";
        object Edit(int turns, double w) => new { quarterTurns = turns, x = 0, y = 0, w, h = w };
        await two.Ann.PostJsonAsync($"{url}/default");
        await two.Ann.PostJsonAsync($"{C}/shirt-images/{b}/default");
        Assert.Equal(400, (await two.Ann.PostAsync($"{url}/edit", Edit(0, 4)).RefusedAsync()).Status);
        Assert.Equal(0, (await two.Ann.PostJsonAsync($"{url}/edit", Edit(0, 1))).Int("moved"));
        var before = await two.Ann.GetByteArrayAsync($"{url}/file");
        var edited = await two.Ann.PostJsonAsync($"{url}/edit", Edit(0, 0.6));
        Assert.Equal((1, 1, 1), (edited.Int("moved"), edited.Int("cutOff"), edited.Int("landmarksKept")));
        var after = await two.Ann.GetAsync($"{url}/file");
        Assert.NotEqual(before, await after.Content.ReadAsByteArrayAsync());
        // Unchanged since: the browser is told to use the copy it has.
        var again = new HttpRequestMessage(HttpMethod.Get, $"{url}/file");
        again.Headers.IfNoneMatch.Add(after.Headers.ETag!);
        Assert.Equal(HttpStatusCode.NotModified, (await two.Ann.SendAsync(again)).StatusCode);
        await (await two.Ann.DeleteAsync(url)).ReadAsync();
        using var db2 = two.Site.Data.Open();
        Assert.All(await db2.ShirtFeatures.Where(f => f.ShirtId == id).ToListAsync(), f => Assert.Null(f.RefBox));
        foreach (var no in new[] { two.Ann.DeleteAsync(url), two.Ann.PostAsync($"{url}/default", null), two.Ann.PostAsync($"{url}/edit", Edit(1, 1)) })
            Assert.Equal(404, (await no.RefusedAsync()).Status);
    }

    [Fact]
    public async Task A_stored_photo_that_is_damaged_cannot_be_edited_or_cropped()
    {
        var id = await NewShirtAsync();
        var a = await NewPhotoAsync(id);
        using (var db = two.Site.Data.Open())
        {
            var file = await db.ShirtImages.Where(i => i.Id == a).Select(i => i.FileId).SingleAsync();
            await db.Set<StoredFileContent>().Where(x => x.FileId == file).ExecuteUpdateAsync(s => s.SetProperty(x => x.Data, new byte[] { 1, 2, 3 }));
        }
        Assert.Equal("That photo couldn't be edited.", (await two.Ann.PostAsync($"{C}/shirt-images/{a}/edit", new { quarterTurns = 1, x = 0, y = 0, w = 1, h = 1 }).RefusedAsync()).Message);
        Assert.Equal(404, (await two.Ann.GetAsync($"{C}/crop?kind=shirt&id={a}&box=0,0,500,500").RefusedAsync()).Status);
    }

    [Fact]
    public async Task Close_ups_and_the_side_a_match_photo_shows()
    {
        foreach (var mode in new[] { "", "negative", "enhanced" })
            Assert.Equal("image/jpeg", (await two.Ann.GetAsync($"{C}/crop?kind=source&id={two.Iconic.SourceImage}&box=100,100,500,500&mode={mode}")).Content.Headers.ContentType!.MediaType);
        Assert.Equal(400, (await two.Ann.GetAsync($"{C}/crop?kind=source&id={two.Iconic.SourceImage}&box=0,0,5000,1").RefusedAsync()).Status);
        Assert.Equal(404, (await two.Ann.GetAsync($"{C}/crop?kind=other&id=1&box=0,0,5,5").RefusedAsync()).Status);
        Assert.Equal(400, (await two.Ann.PutAsync($"{C}/source-images/{two.Iconic.SourceImage}/view", new { view = 99 }).RefusedAsync()).Status);
        await two.Ann.PutJsonAsync($"{C}/source-images/{two.Iconic.SourceImage}/view", new { view = "Front" });
        await two.Ann.PutJsonAsync($"{C}/source-images/{two.Iconic.SourceImage}/view", new { view = (string?)null });
        Assert.True((await two.Ann.GetByteArrayAsync($"{C}/source-images/{two.Iconic.SourceImage}/file")).Length > 100);
    }

    [Fact]
    public async Task Documents()
    {
        var id = await NewShirtAsync();
        var url = $"{C}/shirts/{id}/documents";
        Task<(int, string)> No(string path, params (string, byte[])[] files) => two.Ann.PostAsync(url + path, Json.Form(files, ("description", "d"))).RefusedAsync();
        Assert.StartsWith("Choose at least one document", (await No("")).Item2);
        Assert.StartsWith("a.exe: use a PDF", (await No("", ("a.exe", [1]))).Item2);
        Assert.Equal("a.pdf is empty.", (await No("", ("a.pdf", []))).Item2);
        Assert.StartsWith("a.pdf is too large", (await No("", ("a.pdf", new byte[25 * 1024 * 1024 + 1]))).Item2);
        Assert.StartsWith("Choose at least one photo", (await No("/report-photos")).Item2);
        Assert.StartsWith("Add up to 30", (await No("/report-photos", [.. Enumerable.Range(0, 31).Select(i => ($"{i}.jpg", new byte[] { 1 }))])).Item2);
        Assert.StartsWith("a.jpg is too large", (await No("/report-photos", ("a.jpg", new byte[25 * 1024 * 1024 + 1]))).Item2);
        Assert.StartsWith("a.jpg: use a photo", (await No("/report-photos", ("a.jpg", [1, 2, 3]))).Item2);
        Assert.Equal(1, (await (await two.Ann.PostAsync($"{url}/report-photos", Json.Form([("a.png", TestPhoto.Png())]))).ReadAsync()).GetArrayLength());

        string[] names = ["a.pdf", "b.docx", "c.doc", "d.txt", "e.png", "f.webp", "g.jpg"];
        var added = await (await two.Ann.PostAsync(url, Json.Form(names.Select(n => (n, "x"u8.ToArray())), ("description", " a letter ")))).ReadAsync();
        Assert.Equal(names.Length, added.GetArrayLength());
        Assert.Equal(("a letter", "ann"), (added[0].Str("description"), added[0].Str("uploadedBy")));
        var doc = added[0].Int("id");
        await two.Ann.PutJsonAsync($"{url}/{doc}", new { description = "changed" });
        Assert.Contains("changed", await two.Ann.GetStringAsync(url));
        var download = await two.Ann.GetAsync($"{C}/files/{doc}?download=true");
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition!.DispositionType);
        await (await two.Ann.DeleteAsync($"{url}/{doc}")).ReadAsync();
        Assert.Equal(404, (await two.Ann.DeleteAsync($"{url}/{doc}").RefusedAsync()).Status);
        Assert.Equal(404, (await two.Ann.PutAsync($"{url}/{doc}", new { description = "x" }).RefusedAsync()).Status);
        foreach (var no in new[] { two.Ann.GetAsync($"{C}/shirts/9999/documents"), two.Ann.PutAsync($"{C}/shirts/9999/documents/1", new { description = "" }), two.Ann.DeleteAsync($"{C}/shirts/9999/documents/1"),
            two.Ann.PostAsync($"{C}/shirts/9999/documents", Json.Form([("a.pdf", [1])])), two.Ann.PostAsync($"{C}/shirts/9999/documents/report-photos", Json.Form([("a.jpg", [1])])) })
            Assert.Equal(404, (await no.RefusedAsync()).Status);
    }

    [Fact]
    public async Task What_is_done_in_the_browser_is_logged()
    {
        var url = $"{C}/shirts/{two.Iconic.Shirt}/activity";
        foreach (var step in Enum.GetNames<SetupStep>()) await two.Ann.PostJsonAsync(url, new { activity = "StepOpened", step });
        Assert.Equal(400, (await two.Ann.PostAsync(url, new { activity = "StepOpened" }).RefusedAsync()).Status);
        Assert.Equal(400, (await two.Ann.PostAsync(url, new { activity = 77 }).RefusedAsync()).Status);
        foreach (var activity in new[] { "ReportDownloaded", "CertificateDownloaded", "CertificateDownloaded" }) await two.Ann.PostJsonAsync(url, new { activity });
        await two.Ann.PostJsonAsync($"{C}/shirts/{await NewShirtAsync()}/activity", new { activity = "ReportDownloaded" });
        var log = await two.Root.GetStringAsync("/api/admin/audit-log?pageSize=200");
        foreach (var said in new[] { "Shirt Photos", "TM-100001 version 1", "No issued report", "COA downloaded again" }) Assert.Contains(said, log);
    }

    [Fact]
    public async Task A_shirt_without_photos_cannot_be_studied()
    {
        await using var b = await Bench.OpenAsync();
        using (var db = b.Site.Data.Open()) await db.ShirtImages.ExecuteDeleteAsync();
        Assert.StartsWith("Upload at least one reference photo", (await b.Http.PostAsync($"{Bench.Url}/shirts/{b.Shirt}/fingerprint", null).RefusedAsync()).Message);
        using var after = b.Site.Data.Open();
        Assert.Null(await new Veriworn.Services.Auditing.AuditSubjects(after, new Veriworn.Services.CurrentCompany(after, new FakeCurrentUser("x"))).FindAsync(Veriworn.Core.Enum.AuditSubject.None, "1"));
    }
}
