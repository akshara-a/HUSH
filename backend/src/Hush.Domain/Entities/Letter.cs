using Hush.Domain.Enums;

namespace Hush.Domain.Entities;

public sealed class Letter
{
    public static readonly TimeSpan PublishedLifetime = TimeSpan.FromHours(48);
    public static readonly TimeSpan UnpublishedRetention = TimeSpan.FromHours(24);

    public Guid Id { get; set; } = Guid.NewGuid();
    public string? Title { get; set; }
    public string Content { get; set; } = string.Empty;
    public LetterMood? Mood { get; set; }
    public string? Theme { get; set; }
    public LetterStatus Status { get; set; } = LetterStatus.Pending;
    public bool WasPiiRedacted { get; set; }
    public bool SupportRecommended { get; set; }
    public SupportType SupportType { get; set; } = SupportType.None;
    public string DeletionTokenHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? PublishedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? ContentPurgedAtUtc { get; set; }

    public ICollection<Reaction> Reactions { get; set; } = new List<Reaction>();
    public ICollection<ModerationResult> ModerationResults { get; set; } = new List<ModerationResult>();
    public ICollection<SafetyEvent> SafetyEvents { get; set; } = new List<SafetyEvent>();

    public void Publish(DateTimeOffset nowUtc)
    {
        Status = LetterStatus.Published;
        PublishedAtUtc = nowUtc;
        ExpiresAtUtc = nowUtc.Add(PublishedLifetime);
    }

    public void Hold(DateTimeOffset nowUtc)
    {
        Status = LetterStatus.Held;
        PublishedAtUtc = null;
        ExpiresAtUtc = nowUtc.Add(UnpublishedRetention);
    }

    public void RejectAndPurgeContent(DateTimeOffset nowUtc)
    {
        Status = LetterStatus.Rejected;
        PublishedAtUtc = null;
        Title = null;
        Content = string.Empty;
        ContentPurgedAtUtc = nowUtc;
        ExpiresAtUtc = nowUtc.Add(UnpublishedRetention);
    }

    public bool IsExpired(DateTimeOffset nowUtc) => ExpiresAtUtc <= nowUtc;
}
