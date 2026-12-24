using Hush.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hush.Infrastructure.BackgroundJobs;

public sealed class ExpirationOptions
{
    public const string SectionName = "Expiration";

    public bool Enabled { get; set; } = true;
    public int IntervalMinutes { get; set; } = 5;
}

/// <summary>
/// Periodically removes expired letters (48h published, 24h held/rejected), their reactions,
/// moderation records, and expired safety events so no raw letter data persists beyond retention.
/// </summary>
public sealed class LetterExpirationBackgroundService(
    IServiceScopeFactory scopeFactory,
    IClock clock,
    IOptions<ExpirationOptions> options,
    ILogger<LetterExpirationBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var cfg = options.Value;
        if (!cfg.Enabled)
        {
            logger.LogInformation("Letter expiration background service is disabled by configuration.");
            return;
        }

        var interval = TimeSpan.FromMinutes(Math.Clamp(cfg.IntervalMinutes, 1, 60));
        logger.LogInformation("Letter expiration background service started. IntervalMinutes={Interval}", interval.TotalMinutes);

        using var timer = new PeriodicTimer(interval);
        try
        {
            // Perform one initial sweep on startup to clear any overdue items
            await PurgeExpiredOnceAsync(stoppingToken);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await PurgeExpiredOnceAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Letter expiration background service is stopping.");
        }
    }

    public async Task<int> PurgeExpiredOnceAsync(CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IHushDbContext>();
        var now = clock.UtcNow;

        var expiredLetters = await dbContext.Letters
            .Include(l => l.Reactions)
            .Include(l => l.ModerationResults)
            .Include(l => l.SafetyEvents)
            .Where(l => l.ExpiresAtUtc <= now)
            .ToListAsync(cancellationToken);

        var orphanModeration = await dbContext.ModerationResults
            .Where(m => m.ExpiresAtUtc <= now)
            .ToListAsync(cancellationToken);

        var orphanSafetyEvents = await dbContext.SafetyEvents
            .Where(s => s.ExpiresAtUtc <= now)
            .ToListAsync(cancellationToken);

        if (expiredLetters.Count == 0 && orphanModeration.Count == 0 && orphanSafetyEvents.Count == 0)
        {
            return 0;
        }

        var reactionCount = 0;
        foreach (var letter in expiredLetters)
        {
            reactionCount += letter.Reactions.Count;
            dbContext.Reactions.RemoveRange(letter.Reactions);
            dbContext.ModerationResults.RemoveRange(letter.ModerationResults);
            dbContext.SafetyEvents.RemoveRange(letter.SafetyEvents);
            // Explicitly clear sensitive fields in memory before removal
            letter.Title = null;
            letter.Content = string.Empty;
        }

        dbContext.Letters.RemoveRange(expiredLetters);
        dbContext.ModerationResults.RemoveRange(orphanModeration);
        dbContext.SafetyEvents.RemoveRange(orphanSafetyEvents);

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Expired retention sweep completed. DeletedLetters={Letters} DeletedReactions={Reactions} DeletedModeration={Moderation} DeletedSafetyEvents={SafetyEvents}",
            expiredLetters.Count,
            reactionCount,
            orphanModeration.Count,
            orphanSafetyEvents.Count);

        return expiredLetters.Count;
    }
}
