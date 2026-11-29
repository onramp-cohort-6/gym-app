using FluentValidation;

namespace Core.Application.Features.Platform.Commands.RevokeAllSessions;

public sealed class RevokeAllSessionsCommandValidator : AbstractValidator<RevokeAllSessionsCommand>
{
    public RevokeAllSessionsCommandValidator()
    {
        RuleFor(x => x.Password).NotEmpty();
    }
}
