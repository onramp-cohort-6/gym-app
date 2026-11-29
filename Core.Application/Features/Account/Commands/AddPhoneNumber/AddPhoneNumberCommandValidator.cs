using FluentValidation;

namespace Core.Application.Features.Account.Commands.AddPhoneNumber;

public sealed class AddPhoneNumberCommandValidator : AbstractValidator<AddPhoneNumberCommand>
{
    public AddPhoneNumberCommandValidator()
    {
        RuleFor(x => x.Number)
            .NotEmpty().WithMessage("Number is required")
            .MaximumLength(50).WithMessage("Number must be at most 50 characters");

        RuleFor(x => x.Name)
            .MaximumLength(50).When(x => x.Name is not null)
            .WithMessage("Name must be at most 50 characters");

        RuleFor(x => x.DialCode)
            .MaximumLength(50).When(x => x.DialCode is not null)
            .WithMessage("DialCode must be at most 50 characters");
    }
}
