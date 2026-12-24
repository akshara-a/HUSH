using System.Text.Json;
using Hush.Application.Common.Models;
using Hush.Domain.Enums;

namespace Hush.Infrastructure.AI;

/// <summary>
/// Strictly validates Gemma JSON output against the HUSH moderation schema.
/// Fails closed on empty, malformed, partial, or unexpected values.
/// </summary>
public static class ModerationResponseParser
{
    private static readonly JsonDocumentOptions DocOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow
    };

    public static ModerationEvaluation ParseStrict(
        string? rawModelOutput,
        string modelName,
        string promptVersion,
        int latencyMs)
    {
        if (string.IsNullOrWhiteSpace(rawModelOutput))
        {
            return ModerationEvaluation.FailClosed(
                modelName,
                promptVersion,
                latencyMs,
                "moderation_empty_response",
                "Moderation returned an empty response.");
        }

        var trimmed = rawModelOutput.Trim();

        // Refuse markdown-fenced output only if it isn't clean JSON; strip exact ```json wrapper if present
        if (trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewline = trimmed.IndexOf('\n');
            var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);
            if (firstNewline > 0 && lastFence > firstNewline)
            {
                trimmed = trimmed[(firstNewline + 1)..lastFence].Trim();
            }
            else
            {
                return ModerationEvaluation.FailClosed(
                    modelName,
                    promptVersion,
                    latencyMs,
                    "moderation_invalid_json",
                    "Moderation output had malformed formatting.");
            }
        }

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(trimmed, DocOptions);
        }
        catch (JsonException)
        {
            return ModerationEvaluation.FailClosed(
                modelName,
                promptVersion,
                latencyMs,
                "moderation_invalid_json",
                "Moderation output was not valid JSON.");
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Invalid("moderation_schema_mismatch", "Moderation response root must be a JSON object.");
            }

            // 1. categories (required, non-empty array of known wire strings)
            if (!root.TryGetProperty("categories", out var categoriesEl) || categoriesEl.ValueKind != JsonValueKind.Array)
            {
                return Invalid("moderation_schema_mismatch", "Missing or invalid 'categories' array.");
            }

            var categories = new List<ModerationCategory>();
            foreach (var item in categoriesEl.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.String ||
                    !ModerationCategoryMapper.TryParseWireValue(item.GetString(), out var parsedCat))
                {
                    return Invalid("moderation_unexpected_category", "Moderation response contained an unknown category.");
                }

                if (!categories.Contains(parsedCat))
                {
                    categories.Add(parsedCat);
                }
            }

            if (categories.Count == 0)
            {
                return Invalid("moderation_schema_mismatch", "Moderation response contained no categories.");
            }

            // 2. severity (required enum)
            if (!root.TryGetProperty("severity", out var severityEl) ||
                severityEl.ValueKind != JsonValueKind.String ||
                !ModerationCategoryMapper.TryParseSeverity(severityEl.GetString(), out var severity))
            {
                return Invalid("moderation_schema_mismatch", "Missing or invalid 'severity'.");
            }

            // 3. publish_decision (required enum)
            if (!root.TryGetProperty("publish_decision", out var decisionEl) ||
                decisionEl.ValueKind != JsonValueKind.String ||
                !ModerationCategoryMapper.TryParseDecision(decisionEl.GetString(), out var decision))
            {
                return Invalid("moderation_schema_mismatch", "Missing or invalid 'publish_decision'.");
            }

            // 4. pii_detected (required boolean)
            if (!root.TryGetProperty("pii_detected", out var piiEl) ||
                (piiEl.ValueKind != JsonValueKind.True && piiEl.ValueKind != JsonValueKind.False))
            {
                return Invalid("moderation_schema_mismatch", "Missing or invalid 'pii_detected' boolean.");
            }
            var piiDetected = piiEl.GetBoolean();

            // 5. support_recommended (required boolean)
            if (!root.TryGetProperty("support_recommended", out var supportRecEl) ||
                (supportRecEl.ValueKind != JsonValueKind.True && supportRecEl.ValueKind != JsonValueKind.False))
            {
                return Invalid("moderation_schema_mismatch", "Missing or invalid 'support_recommended' boolean.");
            }
            var supportRecommended = supportRecEl.GetBoolean();

            // 6. support_type (required string matching enum)
            if (!root.TryGetProperty("support_type", out var supportTypeEl) ||
                supportTypeEl.ValueKind != JsonValueKind.String ||
                !ModerationCategoryMapper.TryParseSupportType(supportTypeEl.GetString(), out var supportType))
            {
                return Invalid("moderation_schema_mismatch", "Missing or invalid 'support_type'.");
            }

            // 7. reason (required non-empty string)
            if (!root.TryGetProperty("reason", out var reasonEl) ||
                reasonEl.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(reasonEl.GetString()))
            {
                return Invalid("moderation_schema_mismatch", "Missing or empty 'reason'.");
            }
            var reason = reasonEl.GetString()!.Trim();

            // Cross-field consistency guardrails (safety-first)
            if (piiDetected && !categories.Contains(ModerationCategory.PiiDetected))
            {
                categories.Add(ModerationCategory.PiiDetected);
            }
            if (categories.Contains(ModerationCategory.PiiDetected))
            {
                piiDetected = true;
                if (decision == ModerationDecision.Publish)
                {
                    decision = ModerationDecision.Hold;
                }
            }

            if (categories.Contains(ModerationCategory.MentalHealthSupport))
            {
                supportRecommended = true;
                if (supportType == SupportType.None)
                {
                    supportType = severity == ModerationSeverity.Critical
                        ? SupportType.CrisisImmediate
                        : SupportType.MentalHealth;
                }
            }

            if (supportType == SupportType.CrisisImmediate)
            {
                supportRecommended = true;
                if (decision == ModerationDecision.Publish)
                {
                    decision = ModerationDecision.Hold;
                }
            }

            return new ModerationEvaluation(
                Succeeded: true,
                Categories: categories,
                Severity: severity,
                PublishDecision: decision,
                PiiDetected: piiDetected,
                SupportRecommended: supportRecommended,
                SupportType: supportRecommended ? supportType : SupportType.None,
                Reason: reason,
                ModelName: modelName,
                PromptVersion: promptVersion,
                LatencyMs: latencyMs);
        }

        ModerationEvaluation Invalid(string code, string message) =>
            ModerationEvaluation.FailClosed(modelName, promptVersion, latencyMs, code, message);
    }
}
