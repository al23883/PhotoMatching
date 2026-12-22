using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Veriworn.API.Helpers;
using Veriworn.Core.Enum;
using Veriworn.Services.Auditing;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Auth;
using Veriworn.Services.Models.Common;
using Veriworn.Services.Models.Grading;

namespace Veriworn.API.Filters;

/// <summary>
/// Records the action in the audit log once it has run, whether it worked or not: who did it, for which company, to what,
/// what came of it, and the request for developers.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AuditAttribute(AuditArea area, string action) : Attribute, IAsyncActionFilter
{
    public AuditArea Area => area;
    public string Action => action;

    /// <summary>What the id names. For something being created, the id is the new one in the response.</summary>
    public AuditSubject Subject { get; init; }

    /// <summary>The route value holding the subject's id.</summary>
    public string Id { get; init; } = "id";

    /// <summary>
    /// Keep the request's body with the developer information. Off unless asked for, so a new request with a password,
    /// key or signature in it is never kept by accident.
    /// </summary>
    public bool KeepRequest { get; init; }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var services = http.RequestServices;
        var user = services.GetRequiredService<ICurrentUser>();
        var company = services.GetRequiredService<ICurrentCompany>();
        // Read before the action runs: afterwards a signed-out user, or a deleted shirt, is gone.
        var userId = user.Id;
        var subjectId = context.RouteData.Values[Id]?.ToString();
        var subject = await FindAsync(services, subjectId);
        var companyName = company.Id is null ? null : (await services.GetRequiredService<IAuditSubjects>().FindAsync(AuditSubject.Company, company.Id.ToString()))?.Name;

        var watch = Stopwatch.StartNew();
        var done = await next();
        watch.Stop();

        var error = done.Exception is { } ex && !done.ExceptionHandled ? ex : null;
        var status = error is null ? StatusOf(done.Result) : StatusCodes.Status500InternalServerError;
        var succeeded = status < 400;
        var value = (done.Result as ObjectResult)?.Value;
        // Something just created: its id is in the response.
        if (succeeded && subjectId is null && Subject != AuditSubject.None)
            subject = await FindAsync(services, value?.GetType().GetProperty("Id")?.GetValue(value)?.ToString());

        string? email = null;
        if (value is ApiMeResponse me) userId = me.Id;
        else if (userId is null && context.ActionArguments.Values.OfType<ApiLoginRequest>().FirstOrDefault() is { } login)
        {
            // Only something shaped like an email: people do type their password in the wrong box.
            email = login.Email?.Trim() is { } typed && typed.Contains('@') ? typed : "(not an email address)";
            userId = await services.GetRequiredService<IAuthService>().FindUserIdAsync(login.Email);
        }
        if (userId is null && email is null) return;   // e.g. signing out when not signed in

        var notes = services.GetRequiredService<AuditNotes>();
        subject = notes.Subject ?? subject;
        var entry = new AuditEntry(notes.Area ?? area, notes.Action ?? action)
        {
            UserId = userId, UserEmail = email, CompanyId = company.Id, CompanyName = companyName,
            ShirtId = subject?.ShirtId, Subject = subject?.Name,
            Outcome = !succeeded ? null : notes.Outcome ?? AuditWording.Outcome(context.ActionArguments.Values, value), Succeeded = succeeded,
            IpAddress = RequestDetails.IpAddress(http),
            DeveloperInformation = RequestDetails.ToJson(http, status, watch.ElapsedMilliseconds, MessageOf(value), error,
                KeepRequest ? context.ActionArguments : null),
        };
        var log = services.GetRequiredService<IAuditLog>();
        await log.WriteAsync(entry);
        // Answers save as they are given, so a shirt is graded when a save gives it a grade it didn't have before.
        if (succeeded && value is ApiGradingResponse grading && AuditWording.Grade(grading) is { } grade)
            await log.WriteAsync(entry with { Action = AuditActions.ShirtGraded, Outcome = grade, OnlyIfOutcomeChanged = true });
    }

    private Task<AuditSubjectName?> FindAsync(IServiceProvider services, string? id) =>
        Subject == AuditSubject.None ? Task.FromResult<AuditSubjectName?>(null) : services.GetRequiredService<IAuditSubjects>().FindAsync(Subject, id);

    private static int StatusOf(IActionResult? result) => result switch
    {
        ForbidResult => StatusCodes.Status403Forbidden,
        IStatusCodeActionResult { StatusCode: { } code } => code,
        _ => StatusCodes.Status200OK,
    };

    /// <summary>The reason sent back with a failure.</summary>
    private static string? MessageOf(object? value) => value switch
    {
        string message => message,
        ProblemDetails problem => problem.Detail ?? problem.Title,
        _ => null,
    };
}
