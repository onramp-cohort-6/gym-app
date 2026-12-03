using FluentValidation;

namespace Core.Application.Features.Workspaces.Commands.SuspendWorkspace;

public sealed class SuspendWorkspaceCommandValidator : AbstractValidator<SuspendWorkspaceCommand>
{
    public SuspendWorkspaceCommandValidator()
    {
        RuleFor(x => x.WorkspaceId).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}
