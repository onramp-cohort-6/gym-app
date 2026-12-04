using FluentValidation;

namespace Core.Application.Features.Auth.Commands.CancelMfaReset;

public sealed class CancelMfaResetCommandValidator : AbstractValidator<CancelMfaResetCommand>
{
    public CancelMfaResetCommandValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("The cancel link is incomplete.")
            .MaximumLength(200);
    }
}
