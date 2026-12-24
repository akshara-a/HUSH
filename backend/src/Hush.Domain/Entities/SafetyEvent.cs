using Hush.Domain.Enums;

namespace Hush.Domain.Entities;

/// <summary>
/// Minimal, privacy-preserving safety event metadata. Never stores raw letter text or user identity.
/// </summary>
public sealed class SafetyEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? LetterId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public ModerationSeverity Severity { get; set; }
    public bool SupportShown { get; set; }
    public SupportType SupportType { get; set; } = SupportType.None;
    public DateTimeOffset OccurredAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }

    public Letter? Letter { get; set; }
}
