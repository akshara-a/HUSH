using Hush.Domain.Enums;

namespace Hush.Domain.Entities;

public sealed class Reaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LetterId { get; set; }
    public ReactionType Type { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }

    public Letter Letter { get; set; } = null!;
}
