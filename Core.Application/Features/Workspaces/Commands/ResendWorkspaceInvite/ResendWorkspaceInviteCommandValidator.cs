using FluentValidation;

namespace Core.Application.Features.Workspaces.Commands.ResendWorkspaceInvite;

public sealed class ResendWorkspaceInviteCommandValidator : AbstractValidator<ResendWorkspaceInviteCommand>
{
    public ResendWorkspaceInviteCommandValidator()
    {
        RuleFor(x => x.WorkspaceId).NotEmpty();
        RuleFor(x => x.InviteId).NotEmpty();
    }
}
