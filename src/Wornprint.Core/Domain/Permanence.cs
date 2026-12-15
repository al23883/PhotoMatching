using System.Text.Json.Serialization;
using Wornprint.Core;

namespace Wornprint.Core.Domain;

/// <summary>
/// How long a feature lasts. This drives the scoring: a permanent feature that disagrees rules a photo out,
/// whereas mud that disagrees only says "probably a different match or a different minute".
/// </summary>
public enum Permanence
{
    /// <summary>Manufacturing / heat-press facts: name and number position, pattern alignment, stitching.</summary>
    Permanent,
    /// <summary>Lasts some time but can change: packaging creases, pilling, minor pulls.</summary>
    SemiPermanent,
    /// <summary>Only true for one match (or part of it): mud, grass stains, blood, sweat marks, fresh tears.</summary>
    MatchSpecific,
}
