using Hush.Application.Common.Models;
using Hush.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hush.Application.Common.Interfaces;

public interface IHushDbContext
{
    DbSet<Letter> Letters { get; }
    DbSet<Reaction> Reactions { get; }
    DbSet<ModerationResult> ModerationResults { get; }
    DbSet<SafetyEvent> SafetyEvents { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public interface IOwnerTokenService
{
    string GenerateToken();
    string HashToken(string token);
    bool VerifyToken(string token, string expectedHash);
}

public interface IPiiDetector
{
    PiiAnalysisResult AnalyzeAndRedact(string text);
}

public interface IModerationService
{
    Task<ModerationEvaluation> EvaluateAsync(
        string? title,
        string content,
        CancellationToken cancellationToken = default);
}

public interface ISupportResourceCatalogue
{
    SupportCatalogueResponse GetResources(string? countryCode);
    IReadOnlyList<CountryOptionDto> GetSupportedCountries();
}

public interface ISupportChatService
{
    Task<SupportChatEvaluation> RespondAsync(
        IReadOnlyList<SupportChatMessage> history,
        string userMessage,
        CancellationToken cancellationToken = default);
}
