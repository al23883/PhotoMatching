using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

public sealed record MatchContext(
    string TeamsOrKits, string CompetitionClues, string VenueClues, string DateOrTimeClues,
    string WeatherAndPitch, string MatchPhase);
