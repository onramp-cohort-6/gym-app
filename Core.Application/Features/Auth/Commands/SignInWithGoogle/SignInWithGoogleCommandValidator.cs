using FluentValidation;

namespace Core.Application.Features.Auth.Commands.SignInWithGoogle;

public sealed class SignInWithGoogleCommandValidator : AbstractValidator<SignInWithGoogleCommand>
{
    public SignInWithGoogleCommandValidator()
    {
        // A Google ID token is a ~1-2 KB JWT; the cap only keeps absurd payloads away from the parser.
        RuleFor(x => x.IdToken).NotEmpty().MaximumLength(8192);
        // The client's random nonce (16-128 URL-safe characters); the token's nonce claim must equal it.
        RuleFor(x => x.Nonce).NotEmpty().Length(16, 128).Matches("^[A-Za-z0-9_-]+$");
    }
}
