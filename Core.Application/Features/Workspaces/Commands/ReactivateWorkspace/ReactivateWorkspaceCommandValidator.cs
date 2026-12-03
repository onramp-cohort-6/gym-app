using FluentValidation;

namespace Core.Application.Features.Workspaces.Commands.ReactivateWorkspace;

public sealed class ReactivateWorkspaceCommandValidator : AbstractValidator<ReactivateWorkspaceCommand>
{
    public ReactivateWorkspaceCommandValidator()
    {
        RuleFor(x => x.WorkspaceId).NotEmpty();
    }
}
