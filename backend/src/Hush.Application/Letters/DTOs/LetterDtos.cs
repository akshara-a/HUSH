using Hush.Domain.Enums;

namespace Hush.Application.Letters.DTOs;

public sealed record SubmitLetterRequest(
    string? Title,
    string Content,
    string? Mood,
    string? Theme);

public sealed record SubmitLetterResponse(
    Guid Id,
    string Outcome,
    string Message,
    bool PiiRedacted,
    IReadOnlyList<string> RedactedPiiTypes,
    bool SupportRecommended,
    string SupportType,
    DateTimeOffset? PublishedAtUtc,
    DateTimeOffset? ExpiresAtUtc,
    string? DeletionToken);

public sealed record LetterSummaryDto(
    Guid Id,
    string? Title,
    string Content,
    string? Mood,
    string? Theme,
    DateTimeOffset PublishedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    IReadOnlyList<string> AcknowledgedReactions,
    bool SupportRecommended,
    string SupportType);

public sealed record PagedLettersResponse(
    IReadOnlyList<LetterSummaryDto> Items,
    int Page,
    int PageSize,
    bool HasMore,
    IReadOnlyList<string> AvailableThemes);

public sealed record AddReactionRequest(string ReactionType);

public sealed record AddReactionResponse(
    Guid LetterId,
    string ReactionType,
    string AcknowledgmentMessage);

public static class LetterThemes
{
    public static readonly IReadOnlyList<string> All =
    [
        "grief",
        "loneliness",
        "heartbreak",
        "anxiety",
        "frustration",
        "gratitude",
        "hope",
        "healing",
        "quiet_joy",
        "unspoken"
    ];

    public static string InferFromMood(LetterMood? mood) => mood switch
    {
        LetterMood.Grieving => "grief",
        LetterMood.Lonely => "loneliness",
        LetterMood.Anxious => "anxiety",
        LetterMood.Frustrated => "frustration",
        LetterMood.Grateful => "gratitude",
        LetterMood.Hopeful => "hope",
        LetterMood.QuietJoy => "quiet_joy",
        LetterMood.Heavy => "healing",
        _ => "unspoken"
    };

    public static string NormalizeOrInfer(string? requestedTheme, LetterMood? mood)
    {
        if (!string.IsNullOrWhiteSpace(requestedTheme))
        {
            var normalized = requestedTheme.Trim().ToLowerInvariant().Replace(' ', '_');
            if (All.Contains(normalized))
            {
                return normalized;
            }
        }

        return InferFromMood(mood);
    }
}
