using System.Text.Json.Serialization;
using Wornprint.Core;

namespace Wornprint.Core.Domain;

public enum MatchVerdict { Match, ProbableMatch, Inconclusive, NotMatch }
