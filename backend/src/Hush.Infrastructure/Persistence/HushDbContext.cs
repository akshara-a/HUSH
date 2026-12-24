using Hush.Application.Common.Interfaces;
using Hush.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hush.Infrastructure.Persistence;

public sealed class HushDbContext(DbContextOptions<HushDbContext> options)
    : DbContext(options), IHushDbContext
{
    public DbSet<Letter> Letters => Set<Letter>();
    public DbSet<Reaction> Reactions => Set<Reaction>();
    public DbSet<ModerationResult> ModerationResults => Set<ModerationResult>();
    public DbSet<SafetyEvent> SafetyEvents => Set<SafetyEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HushDbContext).Assembly);
    }
}
