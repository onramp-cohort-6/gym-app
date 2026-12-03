using FluentValidation;

namespace Core.Application.Features.ExternalLogins.Commands.LinkGoogleAccount;

public sealed class LinkGoogleAccountCommandValidator : AbstractValidator<LinkGoogleAccountCommand>
{
    public LinkGoogleAccountCommandValidator()
    {
        RuleFor(x => x.IdToken).NotEmpty().MaximumLength(8192);
        RuleFor(x => x.CurrentPassword).MaximumLength(256);
    }
}
