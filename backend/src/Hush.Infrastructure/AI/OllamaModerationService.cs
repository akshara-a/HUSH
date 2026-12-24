using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hush.Application.Common.Interfaces;
using Hush.Application.Common.Models;
using Hush.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hush.Infrastructure.AI;

/// <summary>
/// Calls a local Ollama instance running Gemma using structured JSON schema enforcement.
/// Never sends user content to external cloud APIs. Strictly fails closed on any error.
/// </summary>
public sealed class OllamaModerationService(
    HttpClient httpClient,
    IOptions<OllamaOptions> options,
    ILogger<OllamaModerationService> logger) : IModerationService
{
    private static readonly object JsonSchema = new
    {
        type = "object",
        properties = new
        {
            categories = new
            {
                type = "array",
                items = new
                {
                    type = "string",
                    @enum = new[]
                    {
                        "safe_expression",
                        "sensitive_emotions",
                        "mental_health_support",
                        "pii_detected",
                        "harmful_content",
                        "spam"
                    }
                }
            },
            severity = new { type = "string", @enum = new[] { "low", "moderate", "high", "critical" } },
            publish_decision = new { type = "string", @enum = new[] { "publish", "hold", "reject" } },
            pii_detected = new { type = "boolean" },
            support_recommended = new { type = "boolean" },
            support_type = new { type = "string", @enum = new[] { "none", "emotional", "mental_health", "crisis_immediate" } },
            reason = new { type = "string" }
        },
        required = new[]
        {
            "categories",
            "severity",
            "publish_decision",
            "pii_detected",
            "support_recommended",
            "support_type",
            "reason"
        }
    };

    private static readonly string[] HighRiskCrisisHints =
    [
        "kill myself", "end my life", "suicide", "want to die", "don't want to live",
        "dont want to live", "better off dead", "goodbye forever", "self harm", "self-harm"
    ];

    public async Task<ModerationEvaluation> EvaluateAsync(
        string? title,
        string content,
        CancellationToken cancellationToken = default)
    {
        var cfg = options.Value;
        var sw = Stopwatch.StartNew();

        var combinedLower = $"{title} {content}".ToLowerInvariant();
        var fallbackCrisisHint = HighRiskCrisisHints.Any(combinedLower.Contains);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(cfg.TimeoutSeconds, 2, 120)));

        try
        {
            var payload = new OllamaChatRequest(
                Model: cfg.Model,
                Stream: false,
                Format: JsonSchema,
                Think: false,
                Options: new OllamaModelOptions(cfg.Temperature),
                Messages:
                [
                    new OllamaMessage("system", ModerationPrompts.SystemPromptV2),
                    new OllamaMessage("user", ModerationPrompts.BuildUserMessage(title, content))
                ]);

            using var response = await httpClient.PostAsJsonAsync(
                "/api/chat",
                payload,
                timeoutCts.Token);

            sw.Stop();
            var latencyMs = (int)sw.ElapsedMilliseconds;

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Ollama moderation returned HTTP {StatusCode}. Model={Model} LatencyMs={LatencyMs}",
                    (int)response.StatusCode,
                    cfg.Model,
                    latencyMs);

                return ModerationEvaluation.FailClosed(
                    cfg.Model,
                    cfg.PromptVersion,
                    latencyMs,
                    "moderation_http_error",
                    "Local moderation service returned an error.",
                    supportRecommended: fallbackCrisisHint,
                    supportType: fallbackCrisisHint ? SupportType.CrisisImmediate : SupportType.None);
            }

            var chatResponse = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(
                cancellationToken: timeoutCts.Token);

            var rawContent = chatResponse?.Message?.Content;
            var parsed = ModerationResponseParser.ParseStrict(
                rawContent,
                cfg.Model,
                cfg.PromptVersion,
                latencyMs);

            if (!parsed.Succeeded)
            {
                logger.LogWarning(
                    "Ollama moderation output failed strict schema validation. Code={Code} Model={Model} LatencyMs={LatencyMs}",
                    parsed.FailureCode,
                    cfg.Model,
                    latencyMs);

                if (fallbackCrisisHint)
                {
                    return ModerationEvaluation.FailClosed(
                        cfg.Model,
                        cfg.PromptVersion,
                        latencyMs,
                        parsed.FailureCode ?? "moderation_invalid_json",
                        parsed.Reason,
                        supportRecommended: true,
                        supportType: SupportType.CrisisImmediate);
                }
            }

            return parsed;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            sw.Stop();
            logger.LogWarning(
                "Ollama moderation timed out after {TimeoutSeconds}s. Model={Model}",
                cfg.TimeoutSeconds,
                cfg.Model);

            return ModerationEvaluation.FailClosed(
                cfg.Model,
                cfg.PromptVersion,
                (int)sw.ElapsedMilliseconds,
                "moderation_timeout",
                "Local moderation timed out.",
                supportRecommended: fallbackCrisisHint,
                supportType: fallbackCrisisHint ? SupportType.CrisisImmediate : SupportType.None);
        }
        catch (HttpRequestException ex)
        {
            sw.Stop();
            logger.LogWarning(
                "Ollama moderation is unavailable ({ErrorType}). Model={Model}",
                ex.GetType().Name,
                cfg.Model);

            return ModerationEvaluation.FailClosed(
                cfg.Model,
                cfg.PromptVersion,
                (int)sw.ElapsedMilliseconds,
                "moderation_unavailable",
                "Local moderation service is currently unavailable.",
                supportRecommended: fallbackCrisisHint,
                supportType: fallbackCrisisHint ? SupportType.CrisisImmediate : SupportType.None);
        }
        catch (JsonException)
        {
            sw.Stop();
            logger.LogWarning(
                "Ollama envelope response could not be parsed. Model={Model}",
                cfg.Model);

            return ModerationEvaluation.FailClosed(
                cfg.Model,
                cfg.PromptVersion,
                (int)sw.ElapsedMilliseconds,
                "moderation_invalid_envelope",
                "Local moderation returned an unreadable response.",
                supportRecommended: fallbackCrisisHint,
                supportType: fallbackCrisisHint ? SupportType.CrisisImmediate : SupportType.None);
        }
    }

    private sealed record OllamaChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("stream")] bool Stream,
        [property: JsonPropertyName("format")] object Format,
        [property: JsonPropertyName("think")] bool Think,
        [property: JsonPropertyName("options")] OllamaModelOptions Options,
        [property: JsonPropertyName("messages")] OllamaMessage[] Messages);

    private sealed record OllamaModelOptions(
        [property: JsonPropertyName("temperature")] double Temperature);

    private sealed record OllamaMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record OllamaChatResponse(
        [property: JsonPropertyName("message")] OllamaMessage? Message);
}
