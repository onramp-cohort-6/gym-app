using FluentValidation;

namespace Core.Application.Features.Auth.Commands.VerifyMfa;

public sealed class VerifyMfaCommandValidator : AbstractValidator<VerifyMfaCommand>
{
    public VerifyMfaCommandValidator()
    {
        RuleFor(x => x.ChallengeToken).NotEmpty().WithMessage("Challenge token is required");
        RuleFor(x => x.Code).NotEmpty().WithMessage("Code is required");
    }
}
