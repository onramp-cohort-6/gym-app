using FluentValidation;
using Core.Application.Common.Validation;

namespace Core.Application.Features.Users.Commands.UpdateUser;

public sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("UserId is required");

        RuleFor(x => x.DateOfBirth)
            .Matches(DateFormats.DateOnlyPattern).When(x => x.DateOfBirth is not null)
            .WithMessage("DateOfBirth must be in ddMMyyyy format");

        When(x => x.Addresses is not null, () =>
        {
            RuleForEach(x => x.Addresses).ChildRules(address =>
            {
                address.RuleFor(a => a.Street).NotEmpty().WithMessage("Street is required");
                address.RuleFor(a => a.City).NotEmpty().WithMessage("City is required");
                address.RuleFor(a => a.PostalCode).NotEmpty().WithMessage("PostalCode is required");
                address.RuleFor(a => a.Country).NotEmpty().WithMessage("Country is required");
            });
        });

        When(x => x.SocialLinks is not null, () =>
        {
            RuleForEach(x => x.SocialLinks).ChildRules(socialLink =>
            {
                socialLink.RuleFor(s => s.Name).NotEmpty().MaximumLength(50).WithMessage("Name is required and must be at most 50 characters");
                socialLink.RuleFor(s => s.Link).NotEmpty().MaximumLength(250).WithMessage("Link is required and must be at most 250 characters");
            });
        });

        When(x => x.PhoneNumbers is not null, () =>
        {
            RuleForEach(x => x.PhoneNumbers).ChildRules(phoneNumber =>
            {
                phoneNumber.RuleFor(p => p.Number).NotEmpty().MaximumLength(50).WithMessage("Number is required and must be at most 50 characters");
            });
        });
    }
}
