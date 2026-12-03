using FluentValidation;

namespace Core.Application.Features.Workspaces.Commands.RevokeWorkspaceInvite;

public sealed class RevokeWorkspaceInviteCommandValidator : AbstractValidator<RevokeWorkspaceInviteCommand>
{
    public RevokeWorkspaceInviteCommandValidator()
    {
        RuleFor(x => x.WorkspaceId).NotEmpty();
        RuleFor(x => x.InviteId).NotEmpty();
    }
}
