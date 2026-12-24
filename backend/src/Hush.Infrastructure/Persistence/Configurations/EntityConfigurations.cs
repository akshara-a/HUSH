using Hush.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hush.Infrastructure.Persistence.Configurations;

public sealed class LetterConfiguration : IEntityTypeConfiguration<Letter>
{
    public void Configure(EntityTypeBuilder<Letter> builder)
    {
        builder.ToTable("letters");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Title).HasMaxLength(120);
        builder.Property(l => l.Content).HasMaxLength(4500).IsRequired();
        builder.Property(l => l.Mood).HasConversion<string>().HasMaxLength(32);
        builder.Property(l => l.Theme).HasMaxLength(40);
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(l => l.SupportType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(l => l.DeletionTokenHash).HasMaxLength(128).IsRequired();

        builder.HasIndex(l => new { l.Status, l.ExpiresAtUtc, l.PublishedAtUtc })
            .HasDatabaseName("ix_letters_status_expires_published");

        builder.HasIndex(l => new { l.Status, l.Theme, l.ExpiresAtUtc })
            .HasDatabaseName("ix_letters_status_theme_expires");

        builder.HasIndex(l => l.ExpiresAtUtc)
            .HasDatabaseName("ix_letters_expires_at_utc");

        builder.HasMany(l => l.Reactions)
            .WithOne(r => r.Letter)
            .HasForeignKey(r => r.LetterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(l => l.ModerationResults)
            .WithOne(m => m.Letter)
            .HasForeignKey(m => m.LetterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(l => l.SafetyEvents)
            .WithOne(s => s.Letter)
            .HasForeignKey(s => s.LetterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ReactionConfiguration : IEntityTypeConfiguration<Reaction>
{
    public void Configure(EntityTypeBuilder<Reaction> builder)
    {
        builder.ToTable("reactions");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Type).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.HasIndex(r => new { r.LetterId, r.Type })
            .HasDatabaseName("ix_reactions_letter_type");
    }
}

public sealed class ModerationResultConfiguration : IEntityTypeConfiguration<ModerationResult>
{
    public void Configure(EntityTypeBuilder<ModerationResult> builder)
    {
        builder.ToTable("moderation_results");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Categories).HasMaxLength(200).IsRequired();
        builder.Property(m => m.Severity).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(m => m.PublishDecision).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(m => m.SupportType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(m => m.Reason).HasMaxLength(320).IsRequired();
        builder.Property(m => m.ModelName).HasMaxLength(80).IsRequired();
        builder.Property(m => m.PromptVersion).HasMaxLength(40).IsRequired();

        builder.HasIndex(m => m.ExpiresAtUtc)
            .HasDatabaseName("ix_moderation_results_expires_at_utc");
        builder.HasIndex(m => m.LetterId)
            .HasDatabaseName("ix_moderation_results_letter_id");
    }
}

public sealed class SafetyEventConfiguration : IEntityTypeConfiguration<SafetyEvent>
{
    public void Configure(EntityTypeBuilder<SafetyEvent> builder)
    {
        builder.ToTable("safety_events");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.EventType).HasMaxLength(64).IsRequired();
        builder.Property(s => s.Severity).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(s => s.SupportType).HasConversion<string>().HasMaxLength(32).IsRequired();

        builder.HasIndex(s => s.ExpiresAtUtc)
            .HasDatabaseName("ix_safety_events_expires_at_utc");
        builder.HasIndex(s => s.OccurredAtUtc)
            .HasDatabaseName("ix_safety_events_occurred_at_utc");
    }
}
