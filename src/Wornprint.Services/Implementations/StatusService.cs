using Microsoft.Extensions.Options;
using Wornprint.Core;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Status;

namespace Wornprint.Services.Implementations;

public sealed class StatusService(IOptions<ClaudeOptions> options) : IStatusService
{
    public ApiStatusResponse Get() => new(
        options.Value.Model,
        !string.IsNullOrWhiteSpace(options.Value.ApiKey)
            || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")));
}
