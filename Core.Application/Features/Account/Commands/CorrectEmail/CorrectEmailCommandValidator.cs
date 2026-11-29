using FluentValidation;

namespace Core.Application.Features.Account.Commands.CorrectEmail;

public sealed class CorrectEmailCommandValidator : AbstractValidator<CorrectEmailCommand>
{
    public CorrectEmailCommandValidator()
    {
        RuleFor(x => x.NewEmail)
            .NotEmpty().WithMessage("Enter your email address.")
            .EmailAddress().WithMessage("Enter a valid email address.")
            .MaximumLength(256);
    }
}
