using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Veriworn.API.Controllers;
using Veriworn.API.Filters;
using Veriworn.Services.Models.Auth;
using Veriworn.Services.Models.Admin;
using Veriworn.Services.Models.Companies;

namespace Veriworn.Tests;

/// <summary>Everything that changes something is in the audit log, so a new address can't be left out by mistake.</summary>
public class AuditCoverageTests
{
    private static readonly List<MethodInfo> Actions = typeof(BaseController).Assembly.GetTypes()
        .Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(ControllerBase)))
        .SelectMany(c => c.GetMethods().Where(m => m.GetCustomAttributes<HttpMethodAttribute>(true).Any())).ToList();

    private static string NameOf(MethodInfo m) => $"{m.DeclaringType!.Name}.{m.Name}";

    [Fact]
    public void Every_change_is_audited()
    {
        var missing = Actions.Where(m => m.GetCustomAttributes<HttpMethodAttribute>(true).Any(h => h.HttpMethods.Any(x => x != "GET")))
            .Where(m => m.GetCustomAttribute<AuditAttribute>() is null).Select(NameOf);
        Assert.Empty(missing);
    }

    [Fact]
    public void Requests_with_a_password_or_key_in_them_are_never_kept()
    {
        Type[] secret = [typeof(ApiLoginRequest), typeof(ApiRegisterRequest), typeof(ApiChangePasswordRequest), typeof(ApiCreateUserRequest),
            typeof(ApiResetPasswordRequest), typeof(ApiClaudeKeyRequest)];
        var takeSecrets = Actions.Where(m => m.GetParameters().Any(p => secret.Contains(p.ParameterType)
            || p.ParameterType.GetProperties().Any(x => x.Name.Contains("Password") || x.Name.Contains("ApiKey")))).ToList();
        Assert.Equal(secret.Length, takeSecrets.Count);
        Assert.All(takeSecrets, m => Assert.False(m.GetCustomAttribute<AuditAttribute>()!.KeepRequest, NameOf(m)));
    }

    [Fact]
    public void An_audited_subjects_id_is_in_the_address_or_the_response()
    {
        foreach (var m in Actions)
            if (m.GetCustomAttribute<AuditAttribute>() is { Id: not "id" } a)
                Assert.Contains(m.GetParameters(), p => p.Name == a.Id);
    }
}
