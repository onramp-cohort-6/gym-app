using FluentValidation;

namespace Core.Application.Features.Account.Commands.DisableMfa;

public sealed class DisableMfaCommandValidator : AbstractValidator<DisableMfaCommand>
{
    public DisableMfaCommandValidator()
    {
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Password) || !string.IsNullOrWhiteSpace(x.Code))
            .WithMessage("Current password or an authentication code is required.");
    }
}
