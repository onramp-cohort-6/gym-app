using FluentValidation;

namespace Core.Application.Features.Auth.Commands.ForgotPassword;

public sealed class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Identifier)
            .NotEmpty().WithMessage("Enter your email or username.")
            .MaximumLength(256);
    }
}
