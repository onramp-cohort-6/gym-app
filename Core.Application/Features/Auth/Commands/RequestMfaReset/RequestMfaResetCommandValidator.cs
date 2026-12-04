using FluentValidation;

namespace Core.Application.Features.Auth.Commands.RequestMfaReset;

public sealed class RequestMfaResetCommandValidator : AbstractValidator<RequestMfaResetCommand>
{
    public RequestMfaResetCommandValidator()
    {
        RuleFor(x => x.Identifier)
            .NotEmpty().WithMessage("Enter your email or username.")
            .MaximumLength(256);
    }
}
