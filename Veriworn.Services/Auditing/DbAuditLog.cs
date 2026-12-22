using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Interfaces;

namespace Veriworn.Services.Auditing;

/// <summary>
/// Writes the audit log to the AuditEvents table, with a database context of its own: the request's may hold changes from
/// something that failed, which must not be saved along with the entry about it.
/// </summary>
public sealed class DbAuditLog(IServiceScopeFactory scopes, ILogger<DbAuditLog> log) : IAuditLog
{
    /// <summary>The same thing done again within this long of the last time adds to that row instead of starting another.</summary>
    public static readonly TimeSpan RepeatWindow = TimeSpan.FromMinutes(10);

    public async Task WriteAsync(AuditEntry entry)
    {
        try { await SaveAsync(entry); }
        // Whatever goes wrong here, the person's own work has been done and must not be reported as failed.
        catch (Exception ex) { log.LogError(ex, "Couldn't write \"{Action}\" to the audit log", entry.Action); }
    }

    private async Task SaveAsync(AuditEntry e)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<VeriwornDbContext>();
        var now = DateTime.UtcNow;
        var user = e.UserId is null ? null : await db.Users.AsNoTracking().Where(u => u.Id == e.UserId)
            .Select(u => new { u.DisplayName, u.Email }).FirstOrDefaultAsync();
        // Signing in and changing a profile aren't done in a company, but for most people there is only one it can be.
        var companyId = e.CompanyId;
        if (companyId is null && e.UserId is not null && e.Area is (AuditArea.SignIn or AuditArea.Profile))
        {
            var theirs = await db.CompanyMembers.Where(m => m.UserId == e.UserId).Select(m => m.CompanyId).Order().Take(2).ToListAsync();
            if (theirs is [var only]) companyId = only;
        }
        var row = new AuditEvent
        {
            CreatedUtc = now, LastUtc = now, Area = e.Area, Action = Cut(e.Action, 100)!,
            UserId = e.UserId, UserName = Cut(user?.DisplayName, 256), UserEmail = Cut(user?.Email ?? e.UserEmail, 256),
            CompanyId = companyId,
            CompanyName = Cut(e.CompanyName ?? await db.Companies.Where(c => c.Id == companyId).Select(c => c.Name).FirstOrDefaultAsync(), 200),
            ShirtId = e.ShirtId, Subject = Cut(e.Subject, 300), Outcome = Cut(e.Outcome, 300), Succeeded = e.Succeeded,
            IpAddress = Cut(e.IpAddress, 45),
            DeveloperInformation = e.DeveloperInformation,
        };

        if (e.OnlyIfOutcomeChanged)
        {
            var before = await db.AuditEvents.Where(x => x.ShirtId == row.ShirtId && x.Action == row.Action)
                .OrderByDescending(x => x.Id).Select(x => x.Outcome).FirstOrDefaultAsync();
            if (before == row.Outcome) return;
        }

        // Only the very last thing they did counts as a repeat, so the order things were done in is never lost.
        var last = await db.AuditEvents.Where(x => x.UserId == row.UserId && x.UserEmail == row.UserEmail).OrderByDescending(x => x.Id).FirstOrDefaultAsync();
        if (last is not null && now - last.LastUtc < RepeatWindow && last.Area == row.Area && last.Action == row.Action && last.Subject == row.Subject
            && last.Outcome == row.Outcome && last.Succeeded == row.Succeeded && last.ShirtId == row.ShirtId && last.CompanyId == row.CompanyId
            && last.IpAddress == row.IpAddress)
        {
            last.Count++;
            last.LastUtc = now;
            last.DeveloperInformation = row.DeveloperInformation;
        }
        else db.AuditEvents.Add(row);
        await db.SaveChangesAsync();
    }

    private static string? Cut(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Length <= max ? s : s[..max];
}
