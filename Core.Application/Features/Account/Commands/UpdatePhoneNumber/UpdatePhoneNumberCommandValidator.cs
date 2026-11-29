using FluentValidation;

namespace Core.Application.Features.Account.Commands.UpdatePhoneNumber;

public sealed class UpdatePhoneNumberCommandValidator : AbstractValidator<UpdatePhoneNumberCommand>
{
    public UpdatePhoneNumberCommandValidator()
    {
        RuleFor(x => x.PhoneNumberId)
            .NotEmpty().WithMessage("PhoneNumberId is required");

        RuleFor(x => x.Number)
            .MaximumLength(50).When(x => x.Number is not null)
            .WithMessage("Number must be at most 50 characters");

        RuleFor(x => x.Name)
            .MaximumLength(50).When(x => x.Name is not null)
            .WithMessage("Name must be at most 50 characters");

        RuleFor(x => x.DialCode)
            .MaximumLength(50).When(x => x.DialCode is not null)
            .WithMessage("DialCode must be at most 50 characters");
    }
}
