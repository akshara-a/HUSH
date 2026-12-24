using Hush.Domain.Enums;

namespace Hush.Application.Common.Models;

public sealed record PiiAnalysisResult(
    bool HasPii,
    IReadOnlyList<string> DetectedTypes,
    string RedactedText);

public sealed record ModerationEvaluation(
    bool Succeeded,
    IReadOnlyList<ModerationCategory> Categories,
    ModerationSeverity Severity,
    ModerationDecision PublishDecision,
    bool PiiDetected,
    bool SupportRecommended,
    SupportType SupportType,
    string Reason,
    string ModelName,
    string PromptVersion,
    int LatencyMs,
    string? FailureCode = null)
{
    public static ModerationEvaluation FailClosed(
        string modelName,
        string promptVersion,
        int latencyMs,
        string failureCode,
        string safeReason,
        bool supportRecommended = false,
        SupportType supportType = SupportType.None)
        => new(
            Succeeded: false,
            Categories: supportRecommended
                ? [ModerationCategory.MentalHealthSupport]
                : [],
            Severity: supportRecommended ? ModerationSeverity.High : ModerationSeverity.Moderate,
            PublishDecision: ModerationDecision.Hold,
            PiiDetected: false,
            SupportRecommended: supportRecommended,
            SupportType: supportType,
            Reason: safeReason,
            ModelName: modelName,
            PromptVersion: promptVersion,
            LatencyMs: latencyMs,
            FailureCode: failureCode);
}

public sealed record CountryOptionDto(string Code, string Name);

public sealed record HelplineResourceDto(
    string Name,
    string Description,
    string? Phone,
    string? TollFree,
    string? SmsOrChat,
    string? Website,
    string Availability,
    bool IsEmergency);

public sealed record SupportCatalogueResponse(
    string CountryCode,
    string CountryName,
    bool IsFallbackToGlobal,
    string VerificationNote,
    IReadOnlyList<HelplineResourceDto> Resources,
    IReadOnlyList<CountryOptionDto> AvailableCountries);
