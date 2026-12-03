using FluentValidation;

namespace Core.Application.Features.Account.Commands.ConfirmPhoneNumber;

public sealed class ConfirmPhoneNumberCommandValidator : AbstractValidator<ConfirmPhoneNumberCommand>
{
    public ConfirmPhoneNumberCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Enter the code from the text message.")
            .Matches(@"^\d{6}$").WithMessage("The code is 6 digits.");
    }
}
