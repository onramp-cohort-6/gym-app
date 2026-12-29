using FluentValidation;
using Core.Domain.Moderation;

namespace Core.Application.Features.Social.Commands.HideContent;

public sealed class HideContentCommandValidator : AbstractValidator<HideContentCommand>
{
    public HideContentCommandValidator()
    {
        RuleFor(x => x.Reason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage("Give a reason.")
            .Must(reason => reason is null || reason.Trim().Length <= ModerationAction.NoteMaxLength)
            .WithMessage($"The reason must be at most {ModerationAction.NoteMaxLength} characters.");
    }
}
