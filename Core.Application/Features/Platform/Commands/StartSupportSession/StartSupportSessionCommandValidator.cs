using FluentValidation;

namespace Core.Application.Features.Platform.Commands.StartSupportSession;

public sealed class StartSupportSessionCommandValidator : AbstractValidator<StartSupportSessionCommand>
{
    public StartSupportSessionCommandValidator()
    {
        RuleFor(x => x.WorkspaceId).NotEmpty();
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
    }
}
