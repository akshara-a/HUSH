using FluentValidation;
using Hush.Application.Letters.DTOs;
using Hush.Domain.Enums;
using MediatR;

namespace Hush.Application.Letters.Commands.SubmitLetter;

public sealed record SubmitLetterCommand(
    string? Title,
    string Content,
    string? Mood,
    string? Theme) : IRequest<SubmitLetterResponse>;

public sealed class SubmitLetterCommandValidator : AbstractValidator<SubmitLetterCommand>
{
    public const int MinContentLength = 10;
    public const int MaxContentLength = 4000;
    public const int MaxTitleLength = 120;

    public SubmitLetterCommandValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(MaxTitleLength)
            .WithMessage($"Title must be {MaxTitleLength} characters or fewer.");

        RuleFor(x => x.Content)
            .NotEmpty()
            .WithMessage("Please write a few words before sending your letter.")
            .MinimumLength(MinContentLength)
            .WithMessage($"Please share at least {MinContentLength} characters.")
            .MaximumLength(MaxContentLength)
            .WithMessage($"Letters are limited to {MaxContentLength} characters.");

        RuleFor(x => x.Mood)
            .Must(m => string.IsNullOrWhiteSpace(m) || Enum.TryParse<LetterMood>(m.Trim().Replace("_", ""), ignoreCase: true, out _))
            .WithMessage("Selected mood is not recognized.");

        RuleFor(x => x.Theme)
            .Must(t => string.IsNullOrWhiteSpace(t) || LetterThemes.All.Contains(t.Trim().ToLowerInvariant().Replace(' ', '_')))
            .WithMessage("Selected theme is not recognized.");
    }
}
