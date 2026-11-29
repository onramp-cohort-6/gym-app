using FluentValidation;

namespace Core.Application.Features.Roles.Commands.CreateRole;

public sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(200).WithMessage("Name must be <= 200 characters");

        RuleFor(x => x.Level)
            .GreaterThanOrEqualTo(0).WithMessage("Level must be >= 0")
            .LessThanOrEqualTo(100).WithMessage("Level must be <= 100");

        RuleFor(x => x.PermissionNames)
            .NotNull().WithMessage("PermissionNames is required");
    }
}
