namespace Veriworn.Services.Vision;

public sealed record MatchContext(
    string TeamsOrKits, string CompetitionClues, string VenueClues, string DateOrTimeClues,
    string WeatherAndPitch, string MatchPhase);
