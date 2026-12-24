using Hush.Domain.Enums;

namespace Hush.Application.Common.Models;

public sealed record SupportChatMessage(string Role, string Content);

public sealed record SupportChatEvaluation(
    bool Succeeded,
    string Reply,
    bool SupportRecommended,
    SupportType SupportType,
    int LatencyMs,
    string? FailureCode = null);

public sealed record SupportChatRequest(
    string Message,
    IReadOnlyList<SupportChatMessage>? History = null);

public sealed record SupportChatResponse(
    string Reply,
    bool SupportRecommended,
    string SupportType,
    bool PiiRedacted,
    bool Degraded);
