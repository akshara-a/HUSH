using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Hush.Api.Middleware;
using Hush.Application;
using Hush.Infrastructure;
using Hush.Infrastructure.Persistence;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) =>
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}"));

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
        {
            Title = "HUSH API",
            Version = "v1",
            Description = "Anonymous expression & local AI safety platform."
        });
    });

    builder.Services.AddHushApplication();
    builder.Services.AddHushInfrastructure(builder.Configuration);

    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:4200"];

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("HushFrontend", policy =>
        {
            policy.WithOrigins(allowedOrigins)
                .WithHeaders("Content-Type", "X-Deletion-Token")
                .WithMethods("GET", "POST", "DELETE", "OPTIONS");
        });
    });

    // Process-ephemeral HMAC key for rate-limit IP bucketing (never persisted or logged)
    var rateLimitKey = RandomNumberGenerator.GetBytes(32);

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (ctx, ct) =>
        {
            ctx.HttpContext.Response.ContentType = "application/problem+json";
            await ctx.HttpContext.Response.WriteAsJsonAsync(new
            {
                title = "Please pause for a moment",
                status = 429,
                detail = "Too many requests were sent in a short window. Please take a breath and try again shortly."
            }, ct);
        };

        options.AddPolicy("letter-submission", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: GetPartitionKey(context, rateLimitKey),
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

        options.AddPolicy("reactions", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: GetPartitionKey(context, rateLimitKey),
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 30,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

        options.AddPolicy("public-read", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: GetPartitionKey(context, rateLimitKey),
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 120,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

        options.AddPolicy("letter-delete", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: GetPartitionKey(context, rateLimitKey),
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 15,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

        options.AddPolicy("support-chat", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: GetPartitionKey(context, rateLimitKey),
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 15,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
    });

    var app = builder.Build();

    // Privacy-safe security headers
    app.Use(async (context, next) =>
    {
        context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
        context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
        context.Response.Headers.TryAdd("Referrer-Policy", "no-referrer");
        context.Response.Headers.TryAdd("Permissions-Policy", "camera=(), microphone=(), geolocation=()");

        if (!context.Request.Path.StartsWithSegments("/swagger"))
        {
            context.Response.Headers.TryAdd(
                "Content-Security-Policy",
                "default-src 'none'; frame-ancestors 'none'; base-uri 'none'");
        }

        await next();
    });

    app.UseMiddleware<ExceptionHandlingMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }
    else if (!app.Environment.IsEnvironment("Testing"))
    {
        app.UseHsts();
        app.UseHttpsRedirection();
    }

    // Do NOT log request/response bodies or client IP details
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0} ms";
    });

    app.UseCors("HushFrontend");
    app.UseRateLimiter();
    app.MapControllers();

    // Minimal health endpoint (no sensitive internals exposed)
    app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "hush-api" }));

    // Safety guard: never allow in-memory database outside Development/Testing
    var useInMemory = app.Configuration.GetValue<bool>("Database:UseInMemory");
    if (useInMemory && !app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
    {
        throw new InvalidOperationException("Database:UseInMemory is only permitted in Development or Testing environments.");
    }
    if (useInMemory)
    {
        Log.Warning("Running with ephemeral in-memory database (Development preview only — letters are not persisted across restarts).");
    }

    // Optional automatic DB migration on startup when explicitly enabled (PostgreSQL only)
    if (!useInMemory && app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HushDbContext>();
        await db.Database.MigrateAsync();
    }

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "HUSH API terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}

static string GetPartitionKey(HttpContext context, byte[] hmacKey)
{
    // Ephemeral keyed HMAC of remote address purely in memory for rate limiting; never persisted, logged, or reversible across restarts.
    var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    var mac = HMACSHA256.HashData(hmacKey, Encoding.UTF8.GetBytes(ip));
    return Convert.ToHexString(mac)[..16];
}

// Required for WebApplicationFactory in integration tests
public partial class Program;
