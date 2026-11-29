using FluentValidation;

namespace Core.Application.Features.Auth.Commands.SendMfaCode;

public sealed class SendMfaCodeCommandValidator : AbstractValidator<SendMfaCodeCommand>
{
    public SendMfaCodeCommandValidator()
    {
        RuleFor(x => x.ChallengeToken).NotEmpty().WithMessage("Challenge token is required");
    }
}
