using FluentValidation;

namespace Core.Application.Features.Workspaces.Commands.InviteWorkspaceMember;

public sealed class InviteWorkspaceMemberCommandValidator : AbstractValidator<InviteWorkspaceMemberCommand>
{
    public InviteWorkspaceMemberCommandValidator()
    {
        RuleFor(x => x.WorkspaceId).NotEmpty();
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.RoleId).NotEmpty();
    }
}
