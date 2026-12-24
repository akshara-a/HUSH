using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Hush.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for generating PostgreSQL EF Core migrations without requiring a running database.
/// </summary>
public sealed class HushDbContextFactory : IDesignTimeDbContextFactory<HushDbContext>
{
    public HushDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("HUSH_POSTGRES_CONNECTION")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? string.Empty;

        var optionsBuilder = new DbContextOptionsBuilder<HushDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsAssembly(typeof(HushDbContext).Assembly.FullName));

        return new HushDbContext(optionsBuilder.Options);
    }
}
