using FluentValidation;

namespace Core.Application.Features.ExternalLogins.Commands.LinkGoogleAccount;

public sealed class LinkGoogleAccountCommandValidator : AbstractValidator<LinkGoogleAccountCommand>
{
    public LinkGoogleAccountCommandValidator()
    {
        RuleFor(x => x.IdToken).NotEmpty().MaximumLength(8192);
        // The client's random nonce (16-128 URL-safe characters); the token's nonce claim must equal it.
        RuleFor(x => x.Nonce).NotEmpty().Length(16, 128).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.CurrentPassword).MaximumLength(256);
    }
}
