using FluentValidation;

namespace Core.Application.Features.Account.Commands.UpdateSocialLink;

public sealed class UpdateSocialLinkCommandValidator : AbstractValidator<UpdateSocialLinkCommand>
{
    public UpdateSocialLinkCommandValidator()
    {
        RuleFor(x => x.SocialLinkId)
            .NotEmpty().WithMessage("SocialLinkId is required");

        RuleFor(x => x.Name)
            .MaximumLength(50).When(x => x.Name is not null)
            .WithMessage("Name must be at most 50 characters");

        RuleFor(x => x.Link)
            .MaximumLength(250).When(x => x.Link is not null)
            .WithMessage("Link must be at most 250 characters");

        RuleFor(x => x.Link)
            .Must(Core.Application.Common.Validation.SafeLink.IsNotScriptable)
            .WithMessage("Link must not use a script or data scheme.");
    }
}
