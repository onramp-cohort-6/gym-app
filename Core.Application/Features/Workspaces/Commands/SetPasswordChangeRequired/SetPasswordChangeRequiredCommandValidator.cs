using FluentValidation;

namespace Core.Application.Features.Workspaces.Commands.SetPasswordChangeRequired;

public sealed class SetPasswordChangeRequiredCommandValidator : AbstractValidator<SetPasswordChangeRequiredCommand>
{
    public SetPasswordChangeRequiredCommandValidator()
    {
        RuleFor(x => x.WorkspaceId).NotEmpty();
    }
}
