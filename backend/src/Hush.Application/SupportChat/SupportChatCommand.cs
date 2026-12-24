using FluentValidation;
using Hush.Application.Common.Interfaces;
using Hush.Application.Common.Models;
using Hush.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Hush.Application.SupportChat;

public sealed record SendSupportChatMessageCommand(
    string Message,
    IReadOnlyList<SupportChatMessage>? History) : IRequest<SupportChatResponse>;

public sealed class SendSupportChatMessageCommandValidator : AbstractValidator<SendSupportChatMessageCommand>
{
    public const int MaxMessageLength = 1000;
    public const int MaxHistoryItems = 12;

    public SendSupportChatMessageCommandValidator()
    {
        RuleFor(x => x.Message)
            .NotEmpty()
            .WithMessage("Please type a message before sending.")
            .MaximumLength(MaxMessageLength)
            .WithMessage($"Messages are limited to {MaxMessageLength} characters.");

        RuleFor(x => x.History)
            .Must(h => h is null || h.Count <= MaxHistoryItems)
            .WithMessage($"Conversation context is limited to {MaxHistoryItems} messages.");

        RuleForEach(x => x.History)
            .ChildRules(item =>
            {
                item.RuleFor(m => m.Role)
                    .Must(r => string.Equals(r, "user", StringComparison.OrdinalIgnoreCase)
                               || string.Equals(r, "assistant", StringComparison.OrdinalIgnoreCase))
                    .WithMessage("History role must be 'user' or 'assistant'.");
                item.RuleFor(m => m.Content)
                    .NotEmpty()
                    .MaximumLength(MaxMessageLength);
            })
            .When(x => x.History is not null);
    }
}

public sealed class SendSupportChatMessageCommandHandler(
    ISupportChatService chatService,
    IPiiDetector piiDetector,
    ILogger<SendSupportChatMessageCommandHandler> logger)
    : IRequestHandler<SendSupportChatMessageCommand, SupportChatResponse>
{
    private static readonly string[] ImmediateCrisisHints =
    [
        "kill myself", "end my life", "suicide", "want to die", "don't want to live",
        "dont want to live", "better off dead", "goodbye forever", "going to hurt myself",
        "self harm", "self-harm", "overdose", "took pills"
    ];

    public async Task<SupportChatResponse> Handle(
        SendSupportChatMessageCommand request,
        CancellationToken cancellationToken)
    {
        // Redact PII locally in memory before passing text to the model. Never stored or logged.
        var msgPii = piiDetector.AnalyzeAndRedact(request.Message.Trim());
        var anyPii = msgPii.HasPii;

        var cleanHistory = (request.History ?? [])
            .Select(m =>
            {
                var pii = piiDetector.AnalyzeAndRedact(m.Content.Trim());
                if (pii.HasPii) anyPii = true;
                var normalizedRole = string.Equals(m.Role, "assistant", StringComparison.OrdinalIgnoreCase)
                    ? "assistant"
                    : "user";
                return new SupportChatMessage(normalizedRole, pii.RedactedText);
            })
            .ToList();

        var lower = request.Message.ToLowerInvariant();
        var crisisHint = ImmediateCrisisHints.Any(lower.Contains);

        var result = await chatService.RespondAsync(cleanHistory, msgPii.RedactedText, cancellationToken);

        var effectiveSupportRecommended = result.SupportRecommended || crisisHint;
        var effectiveSupportType = crisisHint
            ? SupportType.CrisisImmediate
            : result.SupportType;

        if (effectiveSupportRecommended && effectiveSupportType == SupportType.None)
        {
            effectiveSupportType = SupportType.Emotional;
        }

        // Log ONLY non-sensitive operational metadata — never log chat text or reply!
        logger.LogInformation(
            "Support chat handled. Ok={Ok} Degraded={Degraded} PiiRedacted={PiiRedacted} SupportType={SupportType} LatencyMs={LatencyMs}",
            result.Succeeded,
            !result.Succeeded,
            anyPii,
            effectiveSupportType,
            result.LatencyMs);

        return new SupportChatResponse(
            Reply: result.Reply,
            SupportRecommended: effectiveSupportRecommended,
            SupportType: effectiveSupportType.ToWireValue(),
            PiiRedacted: anyPii,
            Degraded: !result.Succeeded);
    }
}
