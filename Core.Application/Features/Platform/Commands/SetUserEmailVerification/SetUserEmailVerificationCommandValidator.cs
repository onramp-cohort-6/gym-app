using FluentValidation;

namespace Core.Application.Features.Platform.Commands.SetUserEmailVerification;

public sealed class SetUserEmailVerificationCommandValidator : AbstractValidator<SetUserEmailVerificationCommand>
{
    public SetUserEmailVerificationCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("Enter a valid email address.")
            .MaximumLength(256)
            .When(x => x.Email is not null);
        RuleFor(x => x)
            .Must(x => x.Email is not null || x.MarkVerified)
            .WithName("Email")
            .WithMessage("Give a new email, mark the email verified, or both.");
    }
}
