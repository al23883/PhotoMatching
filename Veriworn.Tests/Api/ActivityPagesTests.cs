using System.Net;
using Microsoft.EntityFrameworkCore;
using Veriworn.Tests.Support;

namespace Veriworn.Tests.Api;

/// <summary>The audit log site admins read, the pages people open, and a company's own AI log.</summary>
public sealed class ActivityPagesTests(TwoCompanies two) : IClassFixture<TwoCompanies>
{
    [Fact]
    public async Task Pages_opened_are_logged_by_name_without_what_follows_the_question_mark()
    {
        foreach (var path in new[] { $"/iconic/shirts/{two.Iconic.Shirt}?token=secret", $"/iconic/results/{two.Iconic.Run}", "/iconic/libraries/1", "/iconic", $"/other/shirts/{two.Other.Shirt}", "/profile" })
            await two.Ann.PostJsonAsync("/api/page-views", new { path, page = path == "/profile" ? null : "A page" });
        foreach (var path in new[] { null, "https://evil.test", "?x" })
            Assert.Equal(400, (await two.Ann.PostAsync("/api/page-views", new { path }).RefusedAsync()).Status);
        using (var db = two.Site.Data.Open())
        {
            var rows = await db.AuditEvents.Where(a => a.Action == "Page viewed" && a.Succeeded).ToListAsync();
            Assert.Equal(2, rows.Count(r => r.Subject == "Iconic secret shirt"));
            Assert.DoesNotContain(rows, r => r.Outcome!.Contains("secret") || r.Subject == "Other secret shirt" || r.CompanyId == two.Other.Company);
        }

        var log = await two.Root.GetJsonAsync("/api/admin/audit-log?failedOnly=true&search=Page&from=2020-01-01&to=2999-01-01&area=PageViews");
        Assert.True(log.Int("total") > 0);
        foreach (var by in new[] { "company", "user", "ipAddress", "area", "action", "createdUtc", "other" })
            foreach (var descending in new[] { true, false })
                Assert.True((await two.Root.GetJsonAsync($"/api/admin/audit-log?sortBy={by}&descending={descending}&companyId={two.Iconic.Company}")).Int("total") > 0);
        Assert.Equal(0, (await two.Root.GetJsonAsync($"/api/admin/audit-log?hidePageViews=true&companyId={two.Iconic.Company}&search=Page")).Int("total"));
        var id = log.GetProperty("items")[0].GetProperty("id").GetInt64();
        Assert.Contains("page-views", (await two.Root.GetJsonAsync($"/api/admin/audit-log/{id}")).GetRawText());
        Assert.Equal(HttpStatusCode.NotFound, (await two.Root.GetAsync("/api/admin/audit-log/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await two.Boss.GetAsync($"/api/admin/audit-log/{id}")).StatusCode);
    }

    [Fact]
    public async Task The_ai_log_is_for_company_admins()
    {
        const string url = "/api/c/iconic/ai-logs";
        Assert.Equal(400, (await two.Boss.GetAsync(url).RefusedAsync()).Status);
        Assert.Equal(1, (await two.Boss.GetJsonAsync($"{url}?runId={two.Iconic.Run}&shirtId={two.Iconic.Shirt}&stage=scan")).Int("total"));
        Assert.Equal(0, (await two.Boss.GetJsonAsync($"{url}?runId={two.Iconic.Run}&sourceImageId=9&sightingId=9&comparisonId=9")).Int("total"));
        foreach (var other in new[] { $"runId={two.Other.Run}", $"shirtId={two.Other.Shirt}" }) Assert.Equal(404, (await two.Boss.GetAsync($"{url}?{other}").RefusedAsync()).Status);
        Assert.Contains("Iconic prompt", (await two.Boss.GetJsonAsync($"{url}/{two.Iconic.AiLog}")).GetRawText());
        Assert.Equal(404, (await two.Boss.GetAsync($"{url}/{two.Other.AiLog}").RefusedAsync()).Status);
        foreach (var no in new[] { $"{url}?runId={two.Iconic.Run}", $"{url}/{two.Iconic.AiLog}" }) Assert.False((await two.Ann.GetAsync(no)).IsSuccessStatusCode);
    }
}
