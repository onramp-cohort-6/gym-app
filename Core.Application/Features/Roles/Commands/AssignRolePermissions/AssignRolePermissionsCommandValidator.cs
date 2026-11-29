using FluentValidation;

namespace Core.Application.Features.Roles.Commands.AssignRolePermissions;

public sealed class AssignRolePermissionsCommandValidator : AbstractValidator<AssignRolePermissionsCommand>
{
    public AssignRolePermissionsCommandValidator()
    {
        RuleFor(x => x.RoleId)
            .NotEmpty().WithMessage("RoleId is required");

        RuleFor(x => x.PermissionNames)
            .NotNull().WithMessage("PermissionNames is required");
    }
}
