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

/// <summary>A person's own profile and signatures.</summary>
public sealed class ProfilePagesTests(TwoCompanies two) : IClassFixture<TwoCompanies>
{
    private const string Url = "/api/profile", Prefix = "data:image/png;base64,";

    [Fact]
    public async Task Signatures()
    {
        Task<(int, string)> No(IEnumerable<(string, byte[])> files, params (string, string)[] fields) => two.Ann.PostAsync($"{Url}/signatures", Json.Form(files, fields)).RefusedAsync();
        Assert.StartsWith("The drawn signature", (await No([], ("drawn", "hello"))).Item2);
        Assert.StartsWith("The drawn signature", (await No([], ("drawn", Prefix + "***"))).Item2);
        Assert.Equal("Choose an image file to upload.", (await No([], ("label", "x"))).Item2);
        Assert.StartsWith("That image is too large", (await No([("a.png", new byte[5 * 1024 * 1024 + 1])])).Item2);
        Assert.Equal(400, (await No([("a.png", [1, 2])])).Item1);
        var drawn = Prefix + Convert.ToBase64String(TestPhoto.Png(200, 80));
        async Task<JsonElement> Add(params (string, string)[] fields) => (await (await two.Ann.PostAsync($"{Url}/signatures", Json.Form([], [("drawn", drawn), .. fields]))).ReadAsync()).GetProperty("signatures");
        await Add(("label", "One"));
        await Add(("label", "Two"), ("signerName", "Ann"), ("signerRole", "Checker"));
        await (await two.Ann.PostAsync($"{Url}/signatures", Json.Form([("a.png", TestPhoto.Png(200, 80))], ("isDefault", "true"), ("removeBackground", "false"), ("label", "Three")))).ReadAsync();
        var all = (await two.Ann.GetJsonAsync(Url)).GetProperty("signatures").EnumerateArray().ToList();
        Assert.Equal(["Three", "One", "Two"], all.Select(s => s.Str("label")!));
        var (three, two2) = (all[0].Int("id"), all[2].Int("id"));
        Assert.Equal("image/png", (await two.Ann.GetAsync($"{Url}/signatures/{three}/file")).Content.Headers.ContentType!.MediaType);
        var updated = await two.Ann.PutJsonAsync($"{Url}/signatures/{two2}", new { label = " ", signerName = "Ann L", isDefault = true });
        Assert.Equal((two2, "Signature"), (updated.GetProperty("signatures")[0].Int("id"), updated.GetProperty("signatures")[0].Str("label")));
        await (await two.Ann.DeleteAsync($"{Url}/signatures/{two2}")).ReadAsync();
        var left = (await two.Ann.GetJsonAsync(Url)).GetProperty("signatures").EnumerateArray().ToList();
        Assert.Equal([true, false], left.Select(s => s.GetProperty("isDefault").GetBoolean()));
        foreach (var s in left) await (await two.Ann.DeleteAsync($"{Url}/signatures/{s.Int("id")}")).ReadAsync();
        Assert.Equal(404, (await two.Ann.DeleteAsync($"{Url}/signatures/{three}").RefusedAsync()).Status);
    }

    [Fact]
    public async Task The_name() => Assert.Equal("Ann B", (await two.Ann.PutJsonAsync(Url, new { displayName = " Ann B ", useDefaultSignature = true })).Str("displayName"));
}
