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

/// <summary>Photo libraries: linked folders (site admins only) and uploads.</summary>
public sealed class LibraryPagesTests(TwoCompanies two) : IClassFixture<TwoCompanies>, IDisposable
{
    private const string Url = "/api/c/iconic/libraries";
    private readonly string folder = Directory.CreateTempSubdirectory("veriworn-library-").FullName;
    public void Dispose() => Directory.Delete(folder, true);

    [Fact]
    public async Task A_linked_folder_is_copied_in_and_kept_up_to_date()
    {
        Task<(int, string)> No(HttpClient who, object body) => who.PostAsync(Url, body).RefusedAsync();
        Assert.Equal(400, (await No(two.Root, new { name = "x", kind = "Uploaded", location = "" })).Item1);
        Assert.Equal(403, (await No(two.Boss, new { name = "x", kind = "Folder", location = folder })).Item1);
        Assert.StartsWith("Folder not found", (await No(two.Root, new { name = "x", kind = "Folder", location = folder + "-none" })).Item2);
        var final = Directory.CreateDirectory(Path.Combine(folder, "1975-05-28 Final")).FullName;
        for (var i = 0; i < 27; i++) await File.WriteAllBytesAsync(Path.Combine(final, $"{i:00}.jpg"), TestPhoto.Jpeg(60, 40, (byte)(i * 9)));
        await File.WriteAllBytesAsync(Path.Combine(folder, "loose.jpg"), TestPhoto.Jpeg());
        await File.WriteAllTextAsync(Path.Combine(folder, "loose.jpg.json"), """{"event":"Semi, away","date":"23.04.1975","caption":"A caption","credit":"Someone"}""");
        await File.WriteAllTextAsync(Path.Combine(final, "03.json"), "not json");
        await File.WriteAllTextAsync(Path.Combine(folder, "notes.txt"), "not a photo");
        await File.WriteAllBytesAsync(Path.Combine(Directory.CreateDirectory(Path.Combine(folder, "Replay")).FullName, "r.jpg"), TestPhoto.Jpeg(shade: 7));
        var made = await two.Root.PostJsonAsync(Url, new { name = "Linked", kind = "Folder", location = folder });
        Assert.Equal(29, made.GetProperty("summary").Int("added"));
        var id = made.Int("id");
        var photos = await two.Ann.GetJsonAsync($"{Url}/{id}/images");
        Assert.Equal(29, photos.GetArrayLength());
        foreach (var said in new[] { "1975-05-28", "Semi, away", "1975-04-23", "Replay" }) Assert.Contains(said, photos.GetRawText());

        await File.WriteAllBytesAsync(Path.Combine(final, "00.jpg"), TestPhoto.Jpeg(90, 90, 5));
        File.Delete(Path.Combine(final, "01.jpg"));
        await using (var busy = new FileStream(Path.Combine(final, "02.jpg"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var again = await two.Root.PostJsonAsync($"{Url}/{id}/index");
            Assert.Equal(1, again.Int("updated"));
        }
        Directory.Move(folder, folder + "-away");
        Assert.Equal(400, (await two.Root.PostAsync($"{Url}/{id}/index", null).RefusedAsync()).Status);
        Directory.Move(folder + "-away", folder);
        Assert.StartsWith("Photos can only be added", (await two.Ann.PostAsync($"{Url}/{id}/files", Json.Form([("a.jpg", TestPhoto.Jpeg())])).RefusedAsync()).Message);
        // Only a site admin is told where it is on the server.
        Assert.DoesNotContain("veriworn-library", await two.Ann.GetStringAsync(Url));
        Assert.Contains("veriworn-library", await two.Root.GetStringAsync(Url));
        await (await two.Root.DeleteAsync($"{Url}/{id}")).ReadAsync();
        Assert.True(File.Exists(Path.Combine(folder, "loose.jpg")));   // the folder itself is never touched
    }

    [Fact]
    public async Task Uploading_in_one_go()
    {
        Task<(int, string)> No(params (string, byte[])[] files) => two.Ann.PostAsync($"{Url}/upload", Json.Form(files, ("name", ""))).RefusedAsync();
        Assert.Equal("Add at least one photo.", (await No()).Item2);
        Assert.StartsWith("Only image files", (await No(("a.txt", [1]))).Item2);
        Assert.StartsWith("a.jpg is too large", (await No(("a.jpg", new byte[50 * 1024 * 1024 + 1]))).Item2);
        var made = await (await two.Ann.PostAsync($"{Url}/upload", Json.Form([("a.jpg", TestPhoto.Jpeg()), ("a.jpg", TestPhoto.Jpeg(shade: 9))], ("name", " ")))).ReadAsync();
        Assert.StartsWith("Uploaded photos", made.Str("name"));
        Assert.Equal(2, made.GetProperty("summary").Int("total"));
        Assert.Contains("a (2).jpg", await two.Ann.GetStringAsync($"{Url}/{made.Int("id")}/images"));
    }

    [Fact]
    public async Task Uploading_a_folder_in_batches()
    {
        var id = (await two.Ann.PostJsonAsync($"{Url}/upload/start", new { name = "Mine" })).Int("id");
        var saved = await (await two.Ann.PostAsync($"{Url}/{id}/files", Json.Form(
            [("a.jpg", TestPhoto.Jpeg()), ("a.jpg", TestPhoto.Jpeg(shade: 3)), ("notes.txt", [1]), ("fake.jpg", [1, 2]), ("big.jpg", new byte[50 * 1024 * 1024 + 1]), ("z.jpg", TestPhoto.Jpeg(shade: 33))],
            ("paths", "Final/a.jpg"), ("paths", "Final/a.jpg"), ("views", "Back"), ("views", "Nonsense")))).ReadAsync();
        Assert.Equal(3, saved.Int("saved"));
        var photos = await two.Ann.GetStringAsync($"{Url}/{id}/images");
        Assert.Contains("Final/a (2).jpg", photos);
        await two.Ann.PostJsonAsync($"{Url}/{id}/index");
        await (await two.Ann.DeleteAsync($"{Url}/{id}")).ReadAsync();
        Assert.Equal(404, (await two.Ann.PostAsync($"{Url}/{id}/index", null).RefusedAsync()).Status);
        Assert.Equal(404, (await two.Ann.GetAsync($"{Url}/{id}/images").RefusedAsync()).Status);
    }

    /// <summary>Getty isn't connected yet: such a library can be made, and says so when it is read.</summary>
    [Fact]
    public async Task A_getty_library_is_not_ready()
    {
        var id = (await two.Root.PostJsonAsync(Url, new { name = "Getty", kind = "GettyImages", location = "" })).Int("id");
        Assert.Equal(400, (await two.Root.PostAsync($"{Url}/{id}/index", null).RefusedAsync()).Status);
    }
}
