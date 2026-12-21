using System.Text.Json;
using Veriworn.Services.Matching;
using Veriworn.Services.Vision;

namespace Veriworn.Tests;

/// <summary>Only a real mark on the shirt itself, seen in the photo and not on the customer's shirt, can count against it.</summary>
public class MissingMarksTests
{
    private static int Count(string region, string description, string? sleeve = null, string category = "MudOrStain") =>
        MissingMarks.Of(JsonSerializer.Serialize(new[] { new AdditionalObservation(category, region, description) }), sleeve).Count;

    [Theory]
    [InlineData("Shorts, wearer's right leg below hem", "A dark smudge is visible on the shorts just below the shirt hem; it is not on the shirt itself.")]
    [InlineData("Shorts and socks", "Light grass or mud marks on the white shorts and the left sock.")]
    [InlineData("Base layer, right elbow", "Faint dark smudges on the elbow.")]
    [InlineData("Forearms", "Light mud and dirt on the base-layer forearms")]
    [InlineData("Left glove", "Brown mud on the palm.")]
    public void Marks_that_are_not_on_the_shirt_do_not_count(string region, string description) => Assert.Equal(0, Count(region, description));

    [Theory]
    [InlineData("Front body", "No visible mud or stains; the shirt looks clean.")]
    [InlineData("Front", "Shirt looks clean, apart from rain droplets.")]
    [InlineData("Whole shirt", "Shirt is rain-soaked, with no visible mud or grass marks.")]
    [InlineData("Whole back", "Back appears clean, with none of the heavy mud seen on the reference shirt.")]
    public void A_note_that_the_shirt_looks_clean_is_not_a_mark(string region, string description) => Assert.Equal(0, Count(region, description));

    [Theory]
    [InlineData("Front lower body, wearer's left side above shorts", "Brown mud smear near the side seam.")]
    [InlineData("Front chest", "Large fresh red smear, slanting downward; no matching mark on reference shirt.")]
    [InlineData("Front", "Dark smear by the hem; the rest of the shirt looks clean.")]
    [InlineData("Front", "The shirt looks clean apart from a brown smear by the hem.")]
    [InlineData("Right sleeve hem area", "Small dark specks on the sleeve near the patches and on the base layer below the hem.")]
    public void Real_marks_on_the_shirt_still_count(string region, string description) => Assert.Equal(1, Count(region, description));

    [Fact]
    public void A_forearm_is_only_the_shirt_on_long_sleeves()
    {
        Assert.Equal(0, Count("Wearer's left forearm", "Brown mud scuffs.", "Short"));
        Assert.Equal(1, Count("Wearer's left forearm", "Brown mud scuffs.", "Long"));
    }

    [Fact]
    public void Other_notes_and_unreadable_ones_do_not_count()
    {
        Assert.Equal(0, Count("Front", "Creases across the chest.", category: "Other"));
        Assert.Empty(MissingMarks.Of("not json"));
        Assert.Empty(MissingMarks.Of(""));
    }
}
