using FluentValidation;
using Hush.Application.Common.Interfaces;
using Hush.Application.Letters.DTOs;
using Hush.Domain.Entities;
using Hush.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hush.Application.Letters.Commands.AddReaction;

public sealed record AddReactionCommand(Guid LetterId, string ReactionType) : IRequest<AddReactionResponse?>;

public sealed class AddReactionCommandValidator : AbstractValidator<AddReactionCommand>
{
    public AddReactionCommandValidator()
    {
        RuleFor(x => x.LetterId).NotEmpty();
        RuleFor(x => x.ReactionType)
            .NotEmpty()
            .Must(TryParseReaction)
            .WithMessage("Reaction must be one of: i_hear_you, sending_warmth, you_are_not_alone, this_resonates.");
    }

    public static bool TryParseReaction(string? value) => ParseReaction(value) is not null;

    public static ReactionType? ParseReaction(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "i_hear_you" or "ihearyou" => ReactionType.IHearYou,
        "sending_warmth" or "sendingwarmth" => ReactionType.SendingWarmth,
        "you_are_not_alone" or "youarenotalone" => ReactionType.YouAreNotAlone,
        "this_resonates" or "thisresonates" => ReactionType.ThisResonates,
        _ => null
    };

    public static string ToWireValue(ReactionType reaction) => reaction switch
    {
        ReactionType.IHearYou => "i_hear_you",
        ReactionType.SendingWarmth => "sending_warmth",
        ReactionType.YouAreNotAlone => "you_are_not_alone",
        ReactionType.ThisResonates => "this_resonates",
        _ => throw new ArgumentOutOfRangeException(nameof(reaction), reaction, null)
    };
}

public sealed class AddReactionCommandHandler(
    IHushDbContext dbContext,
    IClock clock)
    : IRequestHandler<AddReactionCommand, AddReactionResponse?>
{
    public async Task<AddReactionResponse?> Handle(
        AddReactionCommand request,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var exists = await dbContext.Letters
            .AsNoTracking()
            .AnyAsync(
                l => l.Id == request.LetterId
                     && l.Status == LetterStatus.Published
                     && l.ExpiresAtUtc > now,
                cancellationToken);

        if (!exists)
        {
            return null;
        }

        var reactionType = AddReactionCommandValidator.ParseReaction(request.ReactionType)!
            .Value;

        dbContext.Reactions.Add(new Reaction
        {
            Id = Guid.NewGuid(),
            LetterId = request.LetterId,
            Type = reactionType,
            CreatedAtUtc = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        var wireValue = AddReactionCommandValidator.ToWireValue(reactionType);
        var message = reactionType switch
        {
            ReactionType.IHearYou => "Your quiet acknowledgment was left.",
            ReactionType.SendingWarmth => "Warmth was left softly.",
            ReactionType.YouAreNotAlone => "A gentle reminder was left.",
            ReactionType.ThisResonates => "Quiet resonance was left.",
            _ => "A gentle acknowledgment was left."
        };

        return new AddReactionResponse(request.LetterId, wireValue, message);
    }
}
