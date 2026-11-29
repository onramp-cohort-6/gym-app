using FluentValidation;

namespace Core.Application.Features.Workspaces.Commands.UpdateWorkspaceMemberRole;

public sealed class UpdateWorkspaceMemberRoleCommandValidator : AbstractValidator<UpdateWorkspaceMemberRoleCommand>
{
    public UpdateWorkspaceMemberRoleCommandValidator()
    {
        RuleFor(x => x.WorkspaceId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.RoleId).NotEmpty();
    }
}
