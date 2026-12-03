using FluentValidation;

namespace Core.Application.Features.Account.Commands.SendTestPush;

public sealed class SendTestPushCommandValidator : AbstractValidator<SendTestPushCommand>
{
    public SendTestPushCommandValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(100).When(x => x.Title is not null)
            .WithMessage("Title must be at most 100 characters");

        RuleFor(x => x.Body)
            .MaximumLength(500).When(x => x.Body is not null)
            .WithMessage("Body must be at most 500 characters");
    }
}
