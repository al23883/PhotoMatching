using Wornprint.Core.Domain;
using Wornprint.Core.Grading;
using Wornprint.Core.Matching;

namespace Wornprint.Tests;

public class ReportWordingTests
{
    [Theory]
    [InlineData("I think the reference shirt came from the kit man, 90% sure.", "Your shirt came from the kit man.")]
    [InlineData("bought at auction in 2019", "Bought at auction in 2019.")]
    [InlineData("The target's collar is 80/100 intact", "Your shirt's collar is intact.")]
    public void Outside_text_is_put_into_the_report_wording(string input, string expected) =>
        Assert.Equal(expected, GradingReportBuilder.Sentence(input));
}
