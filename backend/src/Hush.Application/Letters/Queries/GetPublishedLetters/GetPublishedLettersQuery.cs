using Hush.Application.Common.Interfaces;
using Hush.Application.Letters.Commands.AddReaction;
using Hush.Application.Letters.DTOs;
using Hush.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hush.Application.Letters.Queries.GetPublishedLetters;

public sealed record GetPublishedLettersQuery(
    string? Theme = null,
    int Page = 1,
    int PageSize = 12) : IRequest<PagedLettersResponse>;

public sealed class GetPublishedLettersQueryHandler(
    IHushDbContext dbContext,
    IClock clock)
    : IRequestHandler<GetPublishedLettersQuery, PagedLettersResponse>
{
    public async Task<PagedLettersResponse> Handle(
        GetPublishedLettersQuery request,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 50);

        var query = dbContext.Letters
            .AsNoTracking()
            .Include(l => l.Reactions)
            .Where(l => l.Status == LetterStatus.Published && l.ExpiresAtUtc > now);

        if (!string.IsNullOrWhiteSpace(request.Theme) &&
            !string.Equals(request.Theme, "all", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedTheme = request.Theme.Trim().ToLowerInvariant().Replace(' ', '_');
            query = query.Where(l => l.Theme == normalizedTheme);
        }

        var rows = await query
            .OrderByDescending(l => l.PublishedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .ToListAsync(cancellationToken);

        var hasMore = rows.Count > pageSize;
        var items = rows
            .Take(pageSize)
            .Select(l => new LetterSummaryDto(
                Id: l.Id,
                Title: l.Title,
                Content: l.Content,
                Mood: l.Mood?.ToString().ToLowerInvariant(),
                Theme: l.Theme,
                PublishedAtUtc: l.PublishedAtUtc ?? l.CreatedAtUtc,
                ExpiresAtUtc: l.ExpiresAtUtc,
                // Deliberately return distinct gentle reaction types without popularity counts
                AcknowledgedReactions: l.Reactions
                    .Select(r => AddReactionCommandValidator.ToWireValue(r.Type))
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList(),
                SupportRecommended: l.SupportRecommended,
                SupportType: l.SupportType.ToWireValue()))
            .ToList();

        return new PagedLettersResponse(
            Items: items,
            Page: page,
            PageSize: pageSize,
            HasMore: hasMore,
            AvailableThemes: LetterThemes.All);
    }
}
