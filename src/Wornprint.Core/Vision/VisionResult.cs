using System.Text.Json;
using System.Text.Json.Nodes;
using Anthropic;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Wornprint.Core.Vision;

/// <param name="CallId">The AI log's id for this request (<see cref="AiCallEntry.CallId"/>), to link a saved result to it.</param>
public sealed record VisionResult<T>(T Value, long InputTokens, long OutputTokens, int Zooms = 0, decimal CostUsd = 0, Guid CallId = default);
