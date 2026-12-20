using Veriworn.Core.Models;
using Veriworn.Services.Investigations;
using Xunit;

namespace Veriworn.Tests;

public class DescribeShirtTests
{
    [Fact]
    public void Info_for_the_AI_prompt_is_sent_as_its_own_section_when_there_is_any()
    {
        var shirt = new Shirt { Club = "Arsenal", Season = "1998/99", Notes = "  Bought from the player's family. Small repair under the left arm.  " };
        var text = FingerprintService.DescribeShirt(shirt);

        Assert.Contains("Information from the examiner about this shirt", text);
        Assert.Contains("\nBought from the player's family. Small repair under the left arm.", text);
        // Not also tacked on to the typed details.
        Assert.DoesNotContain("Notes:", text);
    }

    [Fact]
    public void No_info_section_when_the_box_is_empty()
    {
        var text = FingerprintService.DescribeShirt(new Shirt { Club = "Arsenal", Notes = "   " });
        Assert.DoesNotContain("Information from the examiner", text);
    }
}
