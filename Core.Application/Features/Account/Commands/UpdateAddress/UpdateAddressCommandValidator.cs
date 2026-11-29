using FluentValidation;

namespace Core.Application.Features.Account.Commands.UpdateAddress;

public sealed class UpdateAddressCommandValidator : AbstractValidator<UpdateAddressCommand>
{
    public UpdateAddressCommandValidator()
    {
        RuleFor(x => x.AddressId)
            .NotEmpty().WithMessage("AddressId is required");

        RuleFor(x => x.Street)
            .MaximumLength(250).When(x => x.Street is not null)
            .WithMessage("Street must be at most 250 characters");

        RuleFor(x => x.City)
            .MaximumLength(100).When(x => x.City is not null)
            .WithMessage("City must be at most 100 characters");

        RuleFor(x => x.PostalCode)
            .MaximumLength(20).When(x => x.PostalCode is not null)
            .WithMessage("PostalCode must be at most 20 characters");

        RuleFor(x => x.Country)
            .MaximumLength(100).When(x => x.Country is not null)
            .WithMessage("Country must be at most 100 characters");

        RuleFor(x => x.Label)
            .MaximumLength(100).When(x => x.Label is not null)
            .WithMessage("Label must be at most 100 characters");

        RuleFor(x => x.Floor)
            .MaximumLength(50).When(x => x.Floor is not null)
            .WithMessage("Floor must be at most 50 characters");
    }
}
