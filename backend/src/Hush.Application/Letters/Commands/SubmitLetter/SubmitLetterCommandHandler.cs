using Hush.Application.Common.Interfaces;
using Hush.Application.Letters.DTOs;
using Hush.Domain.Entities;
using Hush.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Hush.Application.Letters.Commands.SubmitLetter;

public sealed class SubmitLetterCommandHandler(
    IHushDbContext dbContext,
    IModerationService moderationService,
    IPiiDetector piiDetector,
    IOwnerTokenService ownerTokenService,
    IClock clock,
    ILogger<SubmitLetterCommandHandler> logger)
    : IRequestHandler<SubmitLetterCommand, SubmitLetterResponse>
{
    public async Task<SubmitLetterResponse> Handle(
        SubmitLetterCommand request,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        var trimmedTitle = string.IsNullOrWhiteSpace(request.Title) ? null : request.Title.Trim();
        var trimmedContent = request.Content.Trim();

        LetterMood? parsedMood = null;
        if (!string.IsNullOrWhiteSpace(request.Mood) &&
            Enum.TryParse<LetterMood>(request.Mood.Trim().Replace("_", ""), ignoreCase: true, out var moodValue))
        {
            parsedMood = moodValue;
        }

        var normalizedTheme = LetterThemes.NormalizeOrInfer(request.Theme, parsedMood);

        // 1. Deterministic PII detection and redaction (runs locally before persistence)
        var titlePii = trimmedTitle is null
            ? new Common.Models.PiiAnalysisResult(false, [], string.Empty)
            : piiDetector.AnalyzeAndRedact(trimmedTitle);
        var contentPii = piiDetector.AnalyzeAndRedact(trimmedContent);

        var anyPii = titlePii.HasPii || contentPii.HasPii;
        var detectedPiiTypes = titlePii.DetectedTypes
            .Concat(contentPii.DetectedTypes)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var redactedTitle = trimmedTitle is null ? null : titlePii.RedactedText;
        var redactedContent = contentPii.RedactedText;

        // 2. Local AI Guardian moderation (Ollama + Gemma). Fail-closed on any error.
        var moderation = await moderationService.EvaluateAsync(trimmedTitle, trimmedContent, cancellationToken);

        // 3. Enforce privacy & safety invariants deterministically
        var categories = moderation.Categories.ToList();
        var effectiveDecision = moderation.PublishDecision;
        var effectiveSeverity = moderation.Severity;
        var effectivePii = moderation.PiiDetected || anyPii;
        var effectiveSupportRecommended = moderation.SupportRecommended;
        var effectiveSupportType = moderation.SupportType;

        if (anyPii && !categories.Contains(ModerationCategory.PiiDetected))
        {
            categories.Add(ModerationCategory.PiiDetected);
        }

        if (effectivePii && effectiveDecision == ModerationDecision.Publish)
        {
            // Never auto-publish letters containing detected personal information
            effectiveDecision = ModerationDecision.Hold;
        }

        if (!moderation.Succeeded)
        {
            // Strictly fail-closed: unknown moderation status MUST NOT publish
            effectiveDecision = ModerationDecision.Hold;
        }

        if (categories.Contains(ModerationCategory.HarmfulContent) && effectiveDecision == ModerationDecision.Publish)
        {
            effectiveDecision = ModerationDecision.Reject;
        }

        if (categories.Contains(ModerationCategory.Spam) && effectiveDecision == ModerationDecision.Publish)
        {
            effectiveDecision = ModerationDecision.Reject;
        }

        if (categories.Contains(ModerationCategory.MentalHealthSupport) && !effectiveSupportRecommended)
        {
            effectiveSupportRecommended = true;
            if (effectiveSupportType == SupportType.None)
            {
                effectiveSupportType = SupportType.MentalHealth;
            }
        }

        // 4. Create Letter entity with privacy-preserving defaults
        var deletionToken = ownerTokenService.GenerateToken();
        var letter = new Letter
        {
            Id = Guid.NewGuid(),
            Title = redactedTitle,
            Content = redactedContent,
            Mood = parsedMood,
            Theme = normalizedTheme,
            WasPiiRedacted = anyPii,
            SupportRecommended = effectiveSupportRecommended,
            SupportType = effectiveSupportType,
            DeletionTokenHash = ownerTokenService.HashToken(deletionToken),
            CreatedAtUtc = now
        };

        string outcome;
        string userMessage;
        string? returnedDeletionToken = deletionToken;

        switch (effectiveDecision)
        {
            case ModerationDecision.Publish:
                letter.Publish(now);
                outcome = "published";
                userMessage = "Your words have found a place to rest. Your letter is now quietly resting on the anonymous wall and will disappear after 48 hours.";
                break;

            case ModerationDecision.Reject:
                letter.RejectAndPurgeContent(now);
                outcome = "rejected";
                returnedDeletionToken = null;
                userMessage = effectiveSupportRecommended
                    ? "We couldn't place this letter on the public wall to keep everyone safe. If you are going through something painful, compassionate support is available below."
                    : "We couldn't place this letter on the public wall because it appears to cross our community safety boundaries.";
                break;

            default:
                letter.Hold(now);
                outcome = "held";
                userMessage = effectivePii
                    ? "Your words have been received safely. To protect privacy, we detected possible personal information and held this letter off the public wall for now."
                    : !moderation.Succeeded
                        ? "Your words have been received, but our safety guardian couldn't finish checking right now. To keep everyone safe, this letter has been held off the public wall."
                        : "Your words have been received gently. Because this letter carries sensitive themes, it has been kept private rather than placed on the public wall.";
                break;
        }

        var moderationResult = new ModerationResult
        {
            Id = Guid.NewGuid(),
            LetterId = letter.Id,
            Categories = string.Join(',', categories.Distinct().Select(c => c.ToWireValue())),
            Severity = effectiveSeverity,
            PublishDecision = effectiveDecision,
            PiiDetected = effectivePii,
            SupportRecommended = effectiveSupportRecommended,
            SupportType = effectiveSupportType,
            Reason = TruncateReason(moderation.Reason),
            ModelName = moderation.ModelName,
            PromptVersion = moderation.PromptVersion,
            ModerationSucceeded = moderation.Succeeded,
            LatencyMs = moderation.LatencyMs,
            EvaluatedAtUtc = now,
            ExpiresAtUtc = letter.ExpiresAtUtc
        };

        dbContext.Letters.Add(letter);
        dbContext.ModerationResults.Add(moderationResult);

        if (!moderation.Succeeded || effectiveSupportRecommended || effectiveDecision != ModerationDecision.Publish)
        {
            var eventType = !moderation.Succeeded
                ? (moderation.FailureCode ?? "moderation_unavailable")
                : effectiveSupportRecommended
                    ? "support_recommended"
                    : effectivePii
                        ? "pii_held"
                        : effectiveDecision == ModerationDecision.Reject
                            ? "content_rejected"
                            : "content_held";

            dbContext.SafetyEvents.Add(new SafetyEvent
            {
                Id = Guid.NewGuid(),
                LetterId = letter.Id,
                EventType = eventType,
                Severity = effectiveSeverity,
                SupportShown = effectiveSupportRecommended,
                SupportType = effectiveSupportType,
                OccurredAtUtc = now,
                ExpiresAtUtc = now.Add(Letter.UnpublishedRetention)
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // Log ONLY metadata — NEVER log letter title or content!
        logger.LogInformation(
            "Letter processed. LetterId={LetterId} Outcome={Outcome} Severity={Severity} PiiRedacted={PiiRedacted} SupportType={SupportType} ModerationOk={ModerationOk} LatencyMs={LatencyMs}",
            letter.Id,
            outcome,
            effectiveSeverity,
            anyPii,
            effectiveSupportType,
            moderation.Succeeded,
            moderation.LatencyMs);

        return new SubmitLetterResponse(
            Id: letter.Id,
            Outcome: outcome,
            Message: userMessage,
            PiiRedacted: anyPii,
            RedactedPiiTypes: detectedPiiTypes,
            SupportRecommended: effectiveSupportRecommended,
            SupportType: effectiveSupportType.ToWireValue(),
            PublishedAtUtc: letter.PublishedAtUtc,
            ExpiresAtUtc: letter.Status == LetterStatus.Published ? letter.ExpiresAtUtc : null,
            DeletionToken: returnedDeletionToken);
    }

    private static string TruncateReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return "No summary provided.";
        }

        var trimmed = reason.Trim();
        return trimmed.Length <= 300 ? trimmed : trimmed[..300];
    }
}
