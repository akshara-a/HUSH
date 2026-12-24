using Hush.Application.Common.Interfaces;
using Hush.Infrastructure.AI;
using Hush.Infrastructure.BackgroundJobs;
using Hush.Infrastructure.Persistence;
using Hush.Infrastructure.Privacy;
using Hush.Infrastructure.Support;
using Hush.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hush.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddHushInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var useInMemory = configuration.GetValue<bool>("Database:UseInMemory");
        if (useInMemory)
        {
            services.AddDbContext<HushDbContext>(options =>
                options.UseInMemoryDatabase("hush-dev-preview"));
        }
        else
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? Environment.GetEnvironmentVariable("HUSH_POSTGRES_CONNECTION")
                ?? string.Empty;

            services.AddDbContext<HushDbContext>(options =>
                options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.MigrationsAssembly(typeof(HushDbContext).Assembly.FullName);
                    npgsql.EnableRetryOnFailure(maxRetryCount: 3);
                }));
        }

        services.AddScoped<IHushDbContext>(sp => sp.GetRequiredService<HushDbContext>());
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IOwnerTokenService, OwnerTokenService>();
        services.AddSingleton<IPiiDetector, RegexPiiDetector>();
        services.AddSingleton<ISupportResourceCatalogue, SupportResourceCatalogue>();

        services.Configure<OllamaOptions>(configuration.GetSection(OllamaOptions.SectionName));
        services.AddHttpClient<IModerationService, OllamaModerationService>((sp, client) =>
        {
            var opts = configuration.GetSection(OllamaOptions.SectionName).Get<OllamaOptions>() ?? new OllamaOptions();
            client.BaseAddress = new Uri(opts.BaseUrl.TrimEnd('/') + "/");
            // Keep HttpClient timeout slightly above per-request CancellationToken so we surface clean timeout codes
            client.Timeout = TimeSpan.FromSeconds(Math.Clamp(opts.TimeoutSeconds + 5, 10, 130));
        });

        services.AddHttpClient<ISupportChatService, OllamaSupportChatService>((sp, client) =>
        {
            var opts = configuration.GetSection(OllamaOptions.SectionName).Get<OllamaOptions>() ?? new OllamaOptions();
            client.BaseAddress = new Uri(opts.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(Math.Clamp(opts.TimeoutSeconds + 5, 10, 130));
        });

        services.Configure<ExpirationOptions>(configuration.GetSection(ExpirationOptions.SectionName));
        services.AddSingleton<LetterExpirationBackgroundService>();
        services.AddHostedService(sp => sp.GetRequiredService<LetterExpirationBackgroundService>());

        return services;
    }
}
