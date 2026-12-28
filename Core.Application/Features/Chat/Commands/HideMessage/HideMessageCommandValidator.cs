using FluentValidation;
using Core.Domain.Moderation;

namespace Core.Application.Features.Chat.Commands.HideMessage;

public sealed class HideMessageCommandValidator : AbstractValidator<HideMessageCommand>
{
    public HideMessageCommandValidator()
    {
        RuleFor(x => x.Reason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage("Give a reason.")
            .Must(reason => reason is null || reason.Trim().Length <= ModerationAction.NoteMaxLength)
            .WithMessage($"The reason must be at most {ModerationAction.NoteMaxLength} characters.");
    }
}
