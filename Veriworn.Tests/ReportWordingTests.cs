using Veriworn.Services.Grading;

namespace Veriworn.Tests;

public class ReportWordingTests
{
    [Theory]
    [InlineData("I think the reference shirt came from the kit man, 90% sure.", "Your shirt came from the kit man.")]
    [InlineData("bought at auction in 2019", "Bought at auction in 2019.")]
    [InlineData("The target's collar is 80/100 intact", "Your shirt's collar is intact.")]
    [InlineData("The target shirt is short-sleeved", "Your shirt is short-sleeved.")]
    [InlineData("The sleeve length agrees with the target", "The sleeve length agrees with your shirt.")]
    [InlineData("There is no square target with a pale triangle, as on the reference", "There is no square target with a pale triangle, as on your shirt.")]
    [InlineData("A band runs down from the target toward the hem", "A band runs down from the target toward the hem.")]
    [InlineData("The 'target' shape is not there", "The 'target' shape is not there.")]
    public void Outside_text_is_put_into_the_report_wording(string input, string expected) =>
        Assert.Equal(expected, GradingReportBuilder.Sentence(input));
}
