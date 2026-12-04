using FluentValidation;

namespace Core.Application.Features.Account.Commands.AddSocialLink;

public sealed class AddSocialLinkCommandValidator : AbstractValidator<AddSocialLinkCommand>
{
    public AddSocialLinkCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(50).WithMessage("Name must be at most 50 characters");

        RuleFor(x => x.Link)
            .NotEmpty().WithMessage("Link is required")
            .MaximumLength(250).WithMessage("Link must be at most 250 characters")
            .Must(Core.Application.Common.Validation.SafeLink.IsNotScriptable)
            .WithMessage("Link must not use a script or data scheme.");
    }
}
