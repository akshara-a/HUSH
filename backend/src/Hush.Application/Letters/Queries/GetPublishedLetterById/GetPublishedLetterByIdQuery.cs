using Hush.Application.Common.Interfaces;
using Hush.Application.Letters.Commands.AddReaction;
using Hush.Application.Letters.DTOs;
using Hush.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hush.Application.Letters.Queries.GetPublishedLetterById;

public sealed record GetPublishedLetterByIdQuery(Guid Id) : IRequest<LetterSummaryDto?>;

public sealed class GetPublishedLetterByIdQueryHandler(
    IHushDbContext dbContext,
    IClock clock)
    : IRequestHandler<GetPublishedLetterByIdQuery, LetterSummaryDto?>
{
    public async Task<LetterSummaryDto?> Handle(
        GetPublishedLetterByIdQuery request,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var letter = await dbContext.Letters
            .AsNoTracking()
            .Include(l => l.Reactions)
            .FirstOrDefaultAsync(
                l => l.Id == request.Id
                     && l.Status == LetterStatus.Published
                     && l.ExpiresAtUtc > now,
                cancellationToken);

        if (letter is null)
        {
            return null;
        }

        return new LetterSummaryDto(
            Id: letter.Id,
            Title: letter.Title,
            Content: letter.Content,
            Mood: letter.Mood?.ToString().ToLowerInvariant(),
            Theme: letter.Theme,
            PublishedAtUtc: letter.PublishedAtUtc ?? letter.CreatedAtUtc,
            ExpiresAtUtc: letter.ExpiresAtUtc,
            AcknowledgedReactions: letter.Reactions
                .Select(r => AddReactionCommandValidator.ToWireValue(r.Type))
                .Distinct()
                .OrderBy(x => x)
                .ToList(),
            SupportRecommended: letter.SupportRecommended,
            SupportType: letter.SupportType.ToWireValue());
    }
}
