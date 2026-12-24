using Hush.Application.Common.Interfaces;
using Hush.Application.Common.Models;
using Hush.Application.SupportChat;
using Hush.Domain.Enums;
using Hush.Infrastructure.AI;
using Hush.Infrastructure.Privacy;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace Hush.UnitTests;

public sealed class SupportChatTests
{
    [Fact]
    public void ParseStrict_ValidJson_ReturnsReplyAndSupport()
    {
        var json = """
            {
              "reply": "That sounds really tiring. It is okay to pause for a minute tonight.",
              "support_recommended": true,
              "support_type": "emotional"
            }
            """;

        var result = OllamaSupportChatService.ParseStrict(json, 120);

        Assert.True(result.Succeeded);
        Assert.Contains("tiring", result.Reply);
        Assert.True(result.SupportRecommended);
        Assert.Equal(SupportType.Emotional, result.SupportType);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"reply\":\"\",\"support_recommended\":false,\"support_type\":\"none\"}")]
    [InlineData("{\"reply\":\"hi\",\"support_recommended\":\"yes\",\"support_type\":\"none\"}")]
    [InlineData("{\"reply\":\"hi\",\"support_recommended\":false,\"support_type\":\"unknown\"}")]
    public void ParseStrict_InvalidJson_FailsSoftlyWithFallbackAndSupport(string badOutput)
    {
        var result = OllamaSupportChatService.ParseStrict(badOutput, 80);

        Assert.False(result.Succeeded);
        Assert.NotEmpty(result.Reply);
        Assert.True(result.SupportRecommended);
        Assert.NotNull(result.FailureCode);
    }

    [Fact]
    public async Task Handler_RedactsPiiBeforeCallingModel_AndForcesCrisisSupport()
    {
        string? seenMessage = null;
        var chat = Substitute.For<ISupportChatService>();
        chat.RespondAsync(Arg.Any<IReadOnlyList<SupportChatMessage>>(), Arg.Do<string>(s => seenMessage = s), Arg.Any<CancellationToken>())
            .Returns(new SupportChatEvaluation(true, "I hear how heavy this feels.", false, SupportType.None, 95));

        var handler = new SendSupportChatMessageCommandHandler(
            chat,
            new RegexPiiDetector(),
            NullLogger<SendSupportChatMessageCommandHandler>.Instance);

        var response = await handler.Handle(
            new SendSupportChatMessageCommand(
                "I want to die tonight. Reach me at synthetic.user@example.com",
                []),
            CancellationToken.None);

        Assert.NotNull(seenMessage);
        Assert.DoesNotContain("synthetic.user@example.com", seenMessage);
        Assert.Contains("[email removed]", seenMessage);
        Assert.True(response.PiiRedacted);
        Assert.True(response.SupportRecommended);
        Assert.Equal("crisis_immediate", response.SupportType);
    }
}
