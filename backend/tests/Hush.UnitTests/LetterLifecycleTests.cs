using Hush.Application.Common.Interfaces;
using Hush.Application.Common.Models;
using Hush.Application.Letters.Commands.SubmitLetter;
using Hush.Domain.Entities;
using Hush.Domain.Enums;
using Hush.Infrastructure.BackgroundJobs;
using Hush.Infrastructure.Persistence;
using Hush.Infrastructure.Privacy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Hush.UnitTests;

public sealed class LetterLifecycleTests
{
    private sealed class FixedClock(DateTimeOffset initial) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = initial;
    }

    [Fact]
    public async Task SubmitLetter_SafeExpression_PublishesWith48HourExpiry()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var db = CreateInMemoryDb(dbName);
        var now = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedClock(now);

        var mod = Substitute.For<IModerationService>();
        mod.EvaluateAsync(Arg.Any<string?>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ModerationEvaluation(
                true, [ModerationCategory.SafeExpression], ModerationSeverity.Low,
                ModerationDecision.Publish, false, false, SupportType.None,
                "Safe emotional reflection.", "gemma4:e4b", "moderation_v2", 110));

        var handler = new SubmitLetterCommandHandler(
            db, mod, new RegexPiiDetector(), new OwnerTokenService(), clock,
            NullLogger<SubmitLetterCommandHandler>.Instance);

        var res = await handler.Handle(
            new SubmitLetterCommand("Rainy evening", "I missed home today, and writing it down made the evening softer.", "Lonely", null),
            CancellationToken.None);

        Assert.Equal("published", res.Outcome);
        Assert.NotNull(res.DeletionToken);
        Assert.Equal(now.AddHours(48), res.ExpiresAtUtc);
        Assert.False(res.PiiRedacted);
    }

    [Fact]
    public async Task SubmitLetter_ModerationFailure_FailsClosedAndNeverPublishes()
    {
        await using var db = CreateInMemoryDb(Guid.NewGuid().ToString());
        var now = DateTimeOffset.UtcNow;
        var mod = Substitute.For<IModerationService>();
        mod.EvaluateAsync(Arg.Any<string?>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ModerationEvaluation.FailClosed(
                "gemma4:e4b", "moderation_v2", 5000, "moderation_timeout", "Timed out."));

        var handler = new SubmitLetterCommandHandler(
            db, mod, new RegexPiiDetector(), new OwnerTokenService(), new FixedClock(now),
            NullLogger<SubmitLetterCommandHandler>.Instance);

        var res = await handler.Handle(
            new SubmitLetterCommand(null, "A letter submitted while Ollama is unavailable.", null, null),
            CancellationToken.None);

        Assert.Equal("held", res.Outcome);
        Assert.Null(res.PublishedAtUtc);
        var saved = await db.Letters.SingleAsync();
        Assert.Equal(LetterStatus.Held, saved.Status);
        Assert.Single(await db.SafetyEvents.ToListAsync());
    }

    [Fact]
    public async Task SubmitLetter_Rejected_PurgesRawContentImmediately()
    {
        await using var db = CreateInMemoryDb(Guid.NewGuid().ToString());
        var mod = Substitute.For<IModerationService>();
        mod.EvaluateAsync(Arg.Any<string?>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ModerationEvaluation(
                true, [ModerationCategory.HarmfulContent], ModerationSeverity.High,
                ModerationDecision.Reject, false, false, SupportType.None,
                "Harassment content.", "gemma4:e4b", "moderation_v2", 90));

        var handler = new SubmitLetterCommandHandler(
            db, mod, new RegexPiiDetector(), new OwnerTokenService(), new FixedClock(DateTimeOffset.UtcNow),
            NullLogger<SubmitLetterCommandHandler>.Instance);

        var res = await handler.Handle(
            new SubmitLetterCommand("Bad title", "Synthetic prohibited harmful message for testing rejection.", null, null),
            CancellationToken.None);

        Assert.Equal("rejected", res.Outcome);
        Assert.Null(res.DeletionToken);
        var saved = await db.Letters.SingleAsync();
        Assert.Equal(LetterStatus.Rejected, saved.Status);
        Assert.Equal(string.Empty, saved.Content);
        Assert.Null(saved.Title);
        Assert.NotNull(saved.ContentPurgedAtUtc);
    }

    [Fact]
    public async Task ExpirationService_DeletesExpiredLetterReactionsModerationAndSafetyEvents()
    {
        var dbName = Guid.NewGuid().ToString();
        var start = new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);
        var clock = new FixedClock(start);

        var services = new ServiceCollection();
        services.AddDbContext<HushDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddScoped<IHushDbContext>(sp => sp.GetRequiredService<HushDbContext>());
        var sp = services.BuildServiceProvider();

        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HushDbContext>();
            var expiredLetter = new Letter
            {
                Id = Guid.NewGuid(),
                Content = "Expired letter text",
                DeletionTokenHash = "hash1",
                CreatedAtUtc = start
            };
            expiredLetter.Publish(start); // Expires at +48h

            var activeLetter = new Letter
            {
                Id = Guid.NewGuid(),
                Content = "Active letter text",
                DeletionTokenHash = "hash2",
                CreatedAtUtc = start.AddHours(30)
            };
            activeLetter.Publish(start.AddHours(30)); // Expires at +78h

            db.Letters.AddRange(expiredLetter, activeLetter);
            db.Reactions.Add(new Reaction
            {
                LetterId = expiredLetter.Id,
                Type = ReactionType.SendingWarmth,
                CreatedAtUtc = start.AddHours(1)
            });
            db.ModerationResults.Add(new ModerationResult
            {
                LetterId = expiredLetter.Id,
                Categories = "safe_expression",
                Severity = ModerationSeverity.Low,
                PublishDecision = ModerationDecision.Publish,
                Reason = "ok",
                ModelName = "gemma4:e4b",
                PromptVersion = "moderation_v2",
                ModerationSucceeded = true,
                EvaluatedAtUtc = start,
                ExpiresAtUtc = expiredLetter.ExpiresAtUtc
            });
            db.SafetyEvents.Add(new SafetyEvent
            {
                LetterId = expiredLetter.Id,
                EventType = "support_recommended",
                Severity = ModerationSeverity.Moderate,
                OccurredAtUtc = start,
                ExpiresAtUtc = expiredLetter.ExpiresAtUtc
            });
            await db.SaveChangesAsync();
        }

        // Advance past 48h, before 78h
        clock.UtcNow = start.AddHours(49);

        var bg = new LetterExpirationBackgroundService(
            sp.GetRequiredService<IServiceScopeFactory>(),
            clock,
            Options.Create(new ExpirationOptions { Enabled = true, IntervalMinutes = 5 }),
            NullLogger<LetterExpirationBackgroundService>.Instance);

        var deleted = await bg.PurgeExpiredOnceAsync();
        Assert.Equal(1, deleted);

        using (var verifyScope = sp.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<HushDbContext>();
            var remaining = await db.Letters.ToListAsync();
            Assert.Single(remaining);
            Assert.Equal("Active letter text", remaining[0].Content);
            Assert.Empty(await db.Reactions.ToListAsync());
            Assert.Empty(await db.ModerationResults.ToListAsync());
            Assert.Empty(await db.SafetyEvents.ToListAsync());
        }
    }

    private static HushDbContext CreateInMemoryDb(string name)
    {
        var opts = new DbContextOptionsBuilder<HushDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        return new HushDbContext(opts);
    }
}
