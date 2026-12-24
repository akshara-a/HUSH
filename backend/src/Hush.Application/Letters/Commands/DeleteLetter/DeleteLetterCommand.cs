using Hush.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hush.Application.Letters.Commands.DeleteLetter;

public enum DeleteLetterStatus
{
    Deleted,
    NotFound,
    Unauthorized
}

public sealed record DeleteLetterCommand(Guid LetterId, string? DeletionToken) : IRequest<DeleteLetterStatus>;

public sealed class DeleteLetterCommandHandler(
    IHushDbContext dbContext,
    IOwnerTokenService ownerTokenService,
    ILogger<DeleteLetterCommandHandler> logger)
    : IRequestHandler<DeleteLetterCommand, DeleteLetterStatus>
{
    public async Task<DeleteLetterStatus> Handle(
        DeleteLetterCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.DeletionToken))
        {
            return DeleteLetterStatus.Unauthorized;
        }

        var letter = await dbContext.Letters
            .Include(l => l.Reactions)
            .Include(l => l.ModerationResults)
            .Include(l => l.SafetyEvents)
            .FirstOrDefaultAsync(l => l.Id == request.LetterId, cancellationToken);

        if (letter is null)
        {
            return DeleteLetterStatus.NotFound;
        }

        if (string.IsNullOrEmpty(letter.DeletionTokenHash) ||
            !ownerTokenService.VerifyToken(request.DeletionToken.Trim(), letter.DeletionTokenHash))
        {
            return DeleteLetterStatus.Unauthorized;
        }

        dbContext.Reactions.RemoveRange(letter.Reactions);
        dbContext.ModerationResults.RemoveRange(letter.ModerationResults);
        dbContext.SafetyEvents.RemoveRange(letter.SafetyEvents);
        dbContext.Letters.Remove(letter);

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Letter deleted by owner token. LetterId={LetterId}", request.LetterId);
        return DeleteLetterStatus.Deleted;
    }
}
