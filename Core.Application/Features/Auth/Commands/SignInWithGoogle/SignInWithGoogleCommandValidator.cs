using FluentValidation;

namespace Core.Application.Features.Auth.Commands.SignInWithGoogle;

public sealed class SignInWithGoogleCommandValidator : AbstractValidator<SignInWithGoogleCommand>
{
    public SignInWithGoogleCommandValidator()
    {
        // A Google ID token is a ~1-2 KB JWT; the cap only keeps absurd payloads away from the parser.
        RuleFor(x => x.IdToken).NotEmpty().MaximumLength(8192);
    }
}
