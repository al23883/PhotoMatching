using Veriworn.Services.Matching;

namespace Veriworn.Tests;

/// <summary>The AI's lab-style text reads as everyday English, with nothing it found changed.</summary>
public class PlainEnglishTests
{
    [Theory]
    [InlineData("Its kink and flat step cannot be resolved.", "Its kink and flat step can't be made out.")]
    [InlineData("This matches the reference streaks in shape.", "This matches your shirt's streaks in shape.")]
    [InlineData("This matches the reference mud's position.", "This matches your shirt's mud position.")]
    [InlineData("A faint streak like the reference one would not show.", "A faint streak like the one on your shirt would not show.")]
    [InlineData("Reference has several tall spikes. The match has one.", "Your shirt has several tall spikes. The shirt in this photo has one.")]
    [InlineData("It has a hem, as the target does.", "It has a hem, as your shirt does.")]
    [InlineData("That is consistent with the short-sleeved target.", "That fits with your short-sleeved shirt.")]
    [InlineData("There is no concentric diamond 'target' under the dip.", "There is no concentric diamond 'target' under the dip.")]
    [InlineData("The crest is strongly foreshortened.", "The crest is seen at a sharp angle.")]
    [InlineData("The specks are too fine to resolve.", "The specks are too fine to make out.")]
    [InlineData("No crease can be resolved.", "No crease can be made out.")]
    [InlineData("The sleeves agree with the target.", "The sleeves agree with your shirt.")]
    [InlineData("A band runs down from the target toward the hem, with the target above.", "A band runs down from the target toward the hem, with the target above.")]
    [InlineData("Spikes hang below the Z.", "Spikes hang below the Z.")]
    [InlineData("", "")]
    public void Lab_wording_becomes_everyday_english(string written, string shown) => Assert.Equal(shown, PlainEnglish.Of(written));

    [Theory]
    [InlineData("the same on both shirts", "This looks the same on both shirts. It clears the N.")]
    [InlineData("different", "This looks different. On your shirt: It touches the N. In this photo: It clears the N.")]
    [InlineData("can't be resolved on the match shirt", "This can't be made out well enough to compare. It clears the N.")]
    public void A_side_by_side_note_reads_as_sentences(string verdict, string shown) =>
        Assert.Equal(shown, PlainEnglish.Of($"Side-by-side check: {verdict}. Reference: It touches the N. Match: It clears the N. (First look: Consistent (High): Same.)"));
}
