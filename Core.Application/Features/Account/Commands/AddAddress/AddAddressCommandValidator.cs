using FluentValidation;

namespace Core.Application.Features.Account.Commands.AddAddress;

public sealed class AddAddressCommandValidator : AbstractValidator<AddAddressCommand>
{
    public AddAddressCommandValidator()
    {
        RuleFor(x => x.Street)
            .NotEmpty().WithMessage("Street is required")
            .MaximumLength(250).WithMessage("Street must be at most 250 characters");

        RuleFor(x => x.City)
            .NotEmpty().WithMessage("City is required")
            .MaximumLength(100).WithMessage("City must be at most 100 characters");

        RuleFor(x => x.PostalCode)
            .NotEmpty().WithMessage("PostalCode is required")
            .MaximumLength(20).WithMessage("PostalCode must be at most 20 characters");

        RuleFor(x => x.Country)
            .NotEmpty().WithMessage("Country is required")
            .MaximumLength(100).WithMessage("Country must be at most 100 characters");

        RuleFor(x => x.Label)
            .MaximumLength(100).When(x => x.Label is not null)
            .WithMessage("Label must be at most 100 characters");

        RuleFor(x => x.Floor)
            .MaximumLength(50).When(x => x.Floor is not null)
            .WithMessage("Floor must be at most 50 characters");
    }
}
