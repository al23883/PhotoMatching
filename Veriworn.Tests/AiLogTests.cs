using System.Text.Json;
using Anthropic.Models.Beta.Messages;
using Veriworn.Claude;
using Veriworn.Services.Vision;

namespace Veriworn.Tests;

public class AiLogTests
{
    [Fact]
    public void Logged_requests_name_each_image_instead_of_carrying_its_bytes()
    {
        var request = new MessageCreateParams
        {
            Model = "claude-test", MaxTokens = 10,
            Messages =
            [
                new BetaUserMessageParam
                {
                    Content = new List<BetaContentBlockParam>
                    {
                        new BetaImageBlockParam { Source = new BetaBase64ImageSource { Data = "QUJD", MediaType = MediaType.ImagePng } },
                        new BetaImageBlockParam { Source = new BetaBase64ImageSource { Data = "WFla", MediaType = MediaType.ImagePng } },
                        new BetaTextBlockParam { Text = "which shirt?" },
                    },
                },
            ],
        };

        var json = ClaudeVisionClient.RequestJson(request.RawBodyData, new Dictionary<string, string> { ["QUJD"] = "ref.jpg crop [1, 2, 3, 4] (10x10)" });

        Assert.DoesNotContain("QUJD", json);
        Assert.DoesNotContain("WFla", json);
        Assert.Contains("[image: ref.jpg crop [1, 2, 3, 4] (10x10)]", json);
        Assert.Contains("[image omitted: 4 base64 chars]", json);
        Assert.Contains("which shirt?", json);
        Assert.Equal("claude-test", JsonDocument.Parse(json).RootElement.GetProperty("model").GetString());
    }

    [Fact]
    public async Task Trace_scopes_nest_and_follow_awaits()
    {
        using (AiTraceScope.Begin(new(ShirtId: 1, RunId: 2)))
        {
            await Task.Yield();
            using (AiTraceScope.Begin(new(SightingId: 3)))
            {
                var inner = await Task.Run(() => AiTraceScope.Current);
                Assert.Equal(new AiTrace(ShirtId: 1, RunId: 2, SightingId: 3), inner);
            }
            Assert.Equal(new AiTrace(ShirtId: 1, RunId: 2), AiTraceScope.Current);
        }
        Assert.Equal(new AiTrace(), AiTraceScope.Current);
    }
}
