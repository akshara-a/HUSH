using System.Net;
using System.Net.Http.Json;
using Hush.Application.Common.Interfaces;
using Hush.Application.Common.Models;
using Hush.Application.Letters.DTOs;
using Hush.Domain.Enums;
using Hush.Infrastructure.BackgroundJobs;
using Hush.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Hush.IntegrationTests;

public sealed class StubModerationService : IModerationService
{
    public Func<string?, string, ModerationEvaluation> Handler { get; set; } = (_, _) =>
        new ModerationEvaluation(
            true, [ModerationCategory.SafeExpression], ModerationSeverity.Low,
            ModerationDecision.Publish, false, false, SupportType.None,
            "Stubbed safe evaluation.", "stub-gemma", "moderation_v2", 12);

    public Task<ModerationEvaluation> EvaluateAsync(string? title, string content, CancellationToken cancellationToken = default)
        => Task.FromResult(Handler(title, content));
}

public sealed class StubSupportChatService : ISupportChatService
{
    public Task<SupportChatEvaluation> RespondAsync(
        IReadOnlyList<SupportChatMessage> history,
        string userMessage,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new SupportChatEvaluation(
            true,
            "I hear you. Taking a quiet breath right now is okay.",
            true,
            SupportType.Emotional,
            10));
}

public sealed class HushApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"hush-it-{Guid.NewGuid()}";
    public StubModerationService Moderation { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Expiration:Enabled", "false");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<HushDbContext>>();
            services.RemoveAll<HushDbContext>();
            services.RemoveAll<IHushDbContext>();
            services.RemoveAll<IModerationService>();
            services.RemoveAll<ISupportChatService>();

            services.AddDbContext<HushDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
            services.AddScoped<IHushDbContext>(sp => sp.GetRequiredService<HushDbContext>());
            services.AddSingleton<IModerationService>(Moderation);
            services.AddSingleton<ISupportChatService, StubSupportChatService>();
        });
    }
}

public sealed class LettersApiIntegrationTests : IClassFixture<HushApiFactory>
{
    private readonly HushApiFactory _factory;
    private readonly HttpClient _client;

    public LettersApiIntegrationTests(HushApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task FullAnonymousLifecycle_SubmitReadReactAndDeleteWithToken()
    {
        _factory.Moderation.Handler = (_, _) => new ModerationEvaluation(
            true, [ModerationCategory.SafeExpression], ModerationSeverity.Low,
            ModerationDecision.Publish, false, false, SupportType.None,
            "Safe reflection.", "stub-gemma", "moderation_v2", 15);

        // 1. Submit
        var submitResp = await _client.PostAsJsonAsync("/api/letters", new SubmitLetterRequest(
            Title: "Quiet coffee",
            Content: "Sat by the window this morning and felt a small pocket of peace.",
            Mood: "QuietJoy",
            Theme: "quiet_joy"));

        Assert.Equal(HttpStatusCode.Created, submitResp.StatusCode);
        var created = await submitResp.Content.ReadFromJsonAsync<SubmitLetterResponse>();
        Assert.NotNull(created);
        Assert.Equal("published", created.Outcome);
        Assert.NotNull(created.DeletionToken);

        // 2. List & filter
        var listResp = await _client.GetFromJsonAsync<PagedLettersResponse>("/api/letters?theme=quiet_joy");
        Assert.NotNull(listResp);
        Assert.Contains(listResp.Items, l => l.Id == created.Id);

        // 3. Gentle reaction
        var reactResp = await _client.PostAsJsonAsync(
            $"/api/letters/{created.Id}/reactions",
            new AddReactionRequest("sending_warmth"));
        Assert.Equal(HttpStatusCode.Created, reactResp.StatusCode);

        // 4. Verify letter detail shows reaction without popularity counts
        var detail = await _client.GetFromJsonAsync<LetterSummaryDto>($"/api/letters/{created.Id}");
        Assert.NotNull(detail);
        Assert.Contains("sending_warmth", detail.AcknowledgedReactions);

        // 5. Delete without token fails (401), wrong token returns uniform 404 (anti-enumeration)
        var unauthDelete = await _client.DeleteAsync($"/api/letters/{created.Id}");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthDelete.StatusCode);

        var wrongTokenReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/letters/{created.Id}");
        wrongTokenReq.Headers.Add("X-Deletion-Token", "invalid-token-value");
        var wrongTokenResp = await _client.SendAsync(wrongTokenReq);
        Assert.Equal(HttpStatusCode.NotFound, wrongTokenResp.StatusCode);
        Assert.True(wrongTokenResp.Headers.Contains("Content-Security-Policy"));

        // 6. Delete with valid owner token succeeds (204)
        var deleteReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/letters/{created.Id}");
        deleteReq.Headers.Add("X-Deletion-Token", created.DeletionToken);
        var deleteResp = await _client.SendAsync(deleteReq);
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        // 7. Subsequent GET returns 404
        var afterDelete = await _client.GetAsync($"/api/letters/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task SubmitLetter_WhenOllamaUnavailable_HoldsAndNeverAppearsOnWall()
    {
        _factory.Moderation.Handler = (_, _) =>
            ModerationEvaluation.FailClosed(
                "gemma4:e4b", "moderation_v2", 10, "moderation_unavailable", "Ollama unreachable.");

        var resp = await _client.PostAsJsonAsync("/api/letters", new SubmitLetterRequest(
            Title: "Offline check",
            Content: "Testing fail-closed safety when Ollama is offline right now.",
            Mood: "Reflective",
            Theme: "unspoken"));

        Assert.Equal(HttpStatusCode.Accepted, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<SubmitLetterResponse>();
        Assert.NotNull(body);
        Assert.Equal("held", body.Outcome);

        var getResp = await _client.GetAsync($"/api/letters/{body.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResp.StatusCode);
    }

    [Fact]
    public async Task SubmitLetter_WithPii_RedactsAndHoldsOffPublicWall()
    {
        _factory.Moderation.Handler = (_, _) => new ModerationEvaluation(
            true, [ModerationCategory.SafeExpression], ModerationSeverity.Low,
            ModerationDecision.Publish, false, false, SupportType.None,
            "Model missed PII intentionally to verify deterministic safety guard.", "stub-gemma", "moderation_v2", 10);

        var resp = await _client.PostAsJsonAsync("/api/letters", new SubmitLetterRequest(
            Title: null,
            Content: "Write back to me at synthetic.user@example.com whenever you feel ready.",
            Mood: "Lonely",
            Theme: "loneliness"));

        Assert.Equal(HttpStatusCode.Accepted, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<SubmitLetterResponse>();
        Assert.NotNull(body);
        Assert.Equal("held", body.Outcome);
        Assert.True(body.PiiRedacted);
        Assert.Contains("email", body.RedactedPiiTypes);
    }

    [Fact]
    public async Task SupportEndpoint_IndiaReturnsTeleManasAnd112()
    {
        var resp = await _client.GetFromJsonAsync<SupportCatalogueResponse>("/api/support/resources?country=IN");
        Assert.NotNull(resp);
        Assert.Equal("IN", resp.CountryCode);
        Assert.Contains(resp.Resources, r => r.Phone == "14416");
        Assert.Contains(resp.Resources, r => r.TollFree == "1-800-891-4416");
        Assert.Contains(resp.Resources, r => r.Phone == "112" && r.IsEmergency);
    }

    [Fact]
    public async Task SubmitLetter_InvalidPayload_Returns400ProblemDetails()
    {
        var resp = await _client.PostAsJsonAsync("/api/letters", new SubmitLetterRequest(
            Title: null,
            Content: "Short",
            Mood: null,
            Theme: null));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task SupportChat_ReturnsAnonymousReplyAndRedactsPii()
    {
        var resp = await _client.PostAsJsonAsync("/api/support/chat", new SupportChatRequest(
            Message: "Feeling lonely tonight. Email synthetic.chat@example.com",
            History: []));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<SupportChatResponse>();
        Assert.NotNull(body);
        Assert.NotEmpty(body.Reply);
        Assert.True(body.PiiRedacted);
        Assert.True(body.SupportRecommended);
    }
}
