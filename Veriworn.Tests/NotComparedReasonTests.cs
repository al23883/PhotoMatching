using Veriworn.Core.Models;
using Veriworn.Services.Investigations;
using Xunit;

namespace Veriworn.Tests;

public class NotComparedReasonTests
{
    private static readonly ImageScan Ok = new() { Succeeded = true };

    private static Sighting Player(string sleeve = "Short", string kit = "Yes", string identity = "NotVisible", int visibility = 4,
        bool candidate = false, string? prescreen = null, string? prescreenReason = null) =>
        new() { SleeveLength = sleeve, KitMatchesTarget = kit, IdentityMatchesTarget = identity, Visibility = visibility,
                IsCandidate = candidate, Prescreen = prescreen, PrescreenReason = prescreenReason };

    [Fact]
    public void A_compared_photo_has_no_reason() =>
        Assert.Null(InvestigationRunner.NotComparedReason(Ok, [Player(candidate: true)], compared: true, "Short", false));

    [Fact]
    public void A_photo_with_nobody_in_the_kit_says_so() =>
        Assert.Equal("No player in your shirt's kit was found in this photo.",
            InvestigationRunner.NotComparedReason(Ok, [], false, "Short", false));

    [Fact]
    public void The_pre_screen_reason_is_given()
    {
        var reason = InvestigationRunner.NotComparedReason(Ok,
            [Player(sleeve: "Long", candidate: true, prescreen: "Unlikely", prescreenReason: "The match shirt is plainly long-sleeved.")],
            false, "Short", false);
        Assert.Equal("Ruled out by the pre-screen: The match shirt is plainly long-sleeved.", reason);
    }

    [Fact]
    public void A_short_sleeved_player_against_a_long_sleeved_shirt_is_ruled_out_on_sleeve_length()
    {
        var reason = InvestigationRunner.NotComparedReason(Ok, [Player(sleeve: "Short")], false, "Long", false);
        Assert.StartsWith("Ruled out on sleeve length", reason);
        Assert.Contains("short-sleeved", reason);
    }

    [Fact]
    public void A_wrong_number_is_named()
    {
        Assert.Equal("Players found, but none with your shirt's number or name.",
            InvestigationRunner.NotComparedReason(Ok, [Player(identity: "No")], false, "Short", false));
    }

    [Fact]
    public void A_failed_scan_and_a_cost_cap_are_told_apart()
    {
        Assert.Contains("could not be scanned", InvestigationRunner.NotComparedReason(new ImageScan { Succeeded = false }, [], false, null, false));
        Assert.Equal("Not compared: the run reached its cost cap.",
            InvestigationRunner.NotComparedReason(Ok, [Player(candidate: true)], false, "Short", capReached: true));
    }
}
