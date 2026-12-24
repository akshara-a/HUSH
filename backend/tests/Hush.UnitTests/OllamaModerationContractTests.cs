using System.Net;
using System.Text;
using Hush.Domain.Enums;
using Hush.Infrastructure.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Hush.UnitTests;

public sealed class OllamaModerationContractTests
{
    private sealed class StubHttpHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> fn)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => fn(request, cancellationToken);
    }

    private static OllamaModerationService CreateService(HttpMessageHandler handler, int timeoutSeconds = 5)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:11434/") };
        var opts = Options.Create(new OllamaOptions
        {
            BaseUrl = "http://localhost:11434",
            Model = "gemma4:e4b",
            TimeoutSeconds = timeoutSeconds,
            PromptVersion = "moderation_v2"
        });
        return new OllamaModerationService(client, opts, NullLogger<OllamaModerationService>.Instance);
    }

    [Fact]
    public async Task EvaluateAsync_WhenOllamaUnavailable_FailsClosedAndHolds()
    {
        var handler = new StubHttpHandler((_, _) => throw new HttpRequestException("Connection refused"));
        var svc = CreateService(handler);

        var result = await svc.EvaluateAsync(null, "Just feeling tired after a long week.");

        Assert.False(result.Succeeded);
        Assert.Equal(ModerationDecision.Hold, result.PublishDecision);
        Assert.Equal("moderation_unavailable", result.FailureCode);
    }

    [Fact]
    public async Task EvaluateAsync_WhenOllamaTimesOut_FailsClosedAndHolds()
    {
        var handler = new StubHttpHandler(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var svc = CreateService(handler, timeoutSeconds: 2);

        var result = await svc.EvaluateAsync(null, "Waiting for moderation response.");

        Assert.False(result.Succeeded);
        Assert.Equal(ModerationDecision.Hold, result.PublishDecision);
        Assert.Equal("moderation_timeout", result.FailureCode);
    }

    [Fact]
    public async Task EvaluateAsync_WhenGemmaReturnsMalformedJson_FailsClosed()
    {
        var envelope = """{"message":{"role":"assistant","content":"Sure! Here is my verdict: {bad json"}}""";
        var handler = new StubHttpHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(envelope, Encoding.UTF8, "application/json")
        }));
        var svc = CreateService(handler);

        var result = await svc.EvaluateAsync(null, "A reflective evening note.");

        Assert.False(result.Succeeded);
        Assert.Equal(ModerationDecision.Hold, result.PublishDecision);
        Assert.Equal("moderation_invalid_json", result.FailureCode);
    }

    [Fact]
    public async Task EvaluateAsync_WhenOllamaUnavailableAndCrisisLanguagePresent_RecommendsCrisisSupport()
    {
        var handler = new StubHttpHandler((_, _) => throw new HttpRequestException("Connection refused"));
        var svc = CreateService(handler);

        var result = await svc.EvaluateAsync(null, "I feel like I want to die and don't want to live anymore.");

        Assert.False(result.Succeeded);
        Assert.Equal(ModerationDecision.Hold, result.PublishDecision);
        Assert.True(result.SupportRecommended);
        Assert.Equal(SupportType.CrisisImmediate, result.SupportType);
    }
}
