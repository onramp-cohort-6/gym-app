using FluentValidation;

namespace Core.Application.Features.Account.Commands.VerifyEmailCode;

public sealed class VerifyEmailCodeCommandValidator : AbstractValidator<VerifyEmailCodeCommand>
{
    public VerifyEmailCodeCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Enter the code from the email.")
            .Matches(@"^\d{6}$").WithMessage("The code is 6 digits.");
    }
}
