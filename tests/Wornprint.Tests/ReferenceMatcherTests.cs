using Wornprint.Core.Domain;
using Wornprint.Data.Services;

namespace Wornprint.Tests;

public class ReferenceMatcherTests
{
    private static readonly Country England = new() { CountryId = 1, Name = "England" };
    private static readonly Team EnglandTeam = new() { TeamId = 1, Name = "England", IsNational = true, CountryId = 1 };
    private static readonly Team Arsenal = new() { TeamId = 2, Name = "Arsenal", CountryId = 1 };
    private static readonly Team ManUnited = new() { TeamId = 3, Name = "Manchester United", Aliases = [new TeamAlias { Name = "Man Utd" }] };
    private static readonly Team Koln = new() { TeamId = 4, Name = "1. FC Köln" };
    private static readonly Team Brighton = new() { TeamId = 5, Name = "Brighton & Hove Albion" };
    private static readonly Team Milan = new() { TeamId = 6, Name = "AC Milan" };
    private static readonly Team Inter = new() { TeamId = 7, Name = "Inter Milan" };
    private static readonly Team Sporting = new() { TeamId = 8, Name = "Sporting CP" };
    private static readonly Team SportingGijon = new() { TeamId = 9, Name = "Sporting Gijón", Aliases = [new TeamAlias { Name = "Sporting" }] };
    private static readonly KitType Goalkeeper = new() { KitTypeId = 1, Name = "Goalkeeper", Aliases = [new KitTypeAlias { Name = "GK" }] };
    private static readonly Manufacturer Errea = new() { ManufacturerId = 1, Name = "Erreà" };
    private static readonly Competition PremierLeague = new() { CompetitionId = 1, Name = "Premier League" };

    private static ReferenceMatcher Matcher() => new(
        [England], [EnglandTeam, Arsenal, ManUnited, Koln, Brighton, Milan, Inter, Sporting, SportingGijon],
        [PremierLeague], [Errea], [Goalkeeper]);

    [Theory]
    [InlineData("Arsenal")]
    [InlineData("  arsenal ")]
    [InlineData("Arsenal FC")]
    [InlineData("The Arsenal F.C.")]
    public void A_team_matches_by_name_ignoring_case_spacing_and_club_words(string name) =>
        Assert.Same(Arsenal, Matcher().Team(name));

    [Fact]
    public void Accents_are_ignored() => Assert.Same(Errea, Matcher().Manufacturer("ERREA"));

    [Fact]
    public void An_alias_matches() => Assert.Same(ManUnited, Matcher().Team("man utd"));

    [Fact]
    public void Utd_and_ampersand_are_spelled_out_for_the_loose_match()
    {
        Assert.Same(ManUnited, Matcher().Team("Manchester Utd"));
        Assert.Same(Brighton, Matcher().Team("Brighton and Hove Albion FC"));
    }

    [Fact]
    public void Numbers_and_club_words_before_the_name_are_dropped() => Assert.Same(Koln, Matcher().Team("FC Koln"));

    [Fact]
    public void Club_words_do_not_merge_different_teams()
    {
        Assert.Same(Milan, Matcher().Team("Milan"));
        Assert.Same(Inter, Matcher().Team("Inter Milan"));
    }

    [Fact]
    public void An_exact_alias_beats_a_loose_name() => Assert.Same(SportingGijon, Matcher().Team("Sporting"));

    [Fact]
    public void A_loose_match_with_two_candidates_finds_nothing()
    {
        var a = new Team { TeamId = 1, Name = "Rangers FC" };
        var b = new Team { TeamId = 2, Name = "Rangers SC" };
        Assert.Null(new ReferenceMatcher([], [a, b], [], [], []).Team("Rangers"));
    }

    [Fact]
    public void National_filter_separates_a_country_side_from_a_club()
    {
        var club = new Team { TeamId = 10, Name = "Georgia FC" };
        var matcher = new ReferenceMatcher([], [EnglandTeam, club, new Team { TeamId = 11, Name = "Georgia", IsNational = true }], [], [], []);
        Assert.True(matcher.Team("Georgia", national: true)!.IsNational);
        Assert.Same(club, matcher.Team("Georgia", national: false));
        Assert.Null(matcher.Team("England", national: false));
    }

    [Fact]
    public void Countries_kit_types_and_competitions_match()
    {
        var m = Matcher();
        Assert.Same(England, m.Country("england"));
        Assert.Same(Goalkeeper, m.KitType("GK"));
        Assert.Same(PremierLeague, m.Competition("The Premier League"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("FC")]
    public void Blank_or_filler_only_names_find_nothing(string? name) => Assert.Null(Matcher().Team(name));

    [Fact]
    public void A_value_added_later_is_found()
    {
        var m = Matcher();
        var wrexham = new Team { Name = "Wrexham AFC" };
        m.Add(wrexham);
        Assert.Same(wrexham, m.Team("Wrexham"));
    }
}
