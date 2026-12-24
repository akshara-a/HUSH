using Hush.Domain.Enums;

namespace Hush.Domain.Entities;

public sealed class ModerationResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LetterId { get; set; }

    /// <summary>Comma-delimited canonical category wire names (e.g. "sensitive_emotions,mental_health_support").</summary>
    public string Categories { get; set; } = string.Empty;

    public ModerationSeverity Severity { get; set; }
    public ModerationDecision PublishDecision { get; set; }
    public bool PiiDetected { get; set; }
    public bool SupportRecommended { get; set; }
    public SupportType SupportType { get; set; } = SupportType.None;

    /// <summary>Short, non-sensitive summary reason. Never stores raw letter text.</summary>
    public string Reason { get; set; } = string.Empty;

    public string ModelName { get; set; } = string.Empty;
    public string PromptVersion { get; set; } = string.Empty;
    public bool ModerationSucceeded { get; set; }
    public int LatencyMs { get; set; }
    public DateTimeOffset EvaluatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }

    public Letter Letter { get; set; } = null!;
}
