using FluentValidation;

namespace Core.Application.Features.Users.Commands.BulkDeleteUsers;

public sealed class BulkDeleteUsersCommandValidator : AbstractValidator<BulkDeleteUsersCommand>
{
    public BulkDeleteUsersCommandValidator()
    {
        RuleFor(x => x.UserIds)
            .NotNull().WithMessage("UserIds is required")
            .Must(ids => ids is { Count: > 0 }).WithMessage("UserIds must contain at least one id")
            .Must(ids => ids is null || ids.Count <= BulkDeleteUsersCommand.MaxUsers)
                .WithMessage($"UserIds can contain at most {BulkDeleteUsersCommand.MaxUsers} ids")
            .Must(ids => ids is null || ids.All(id => id != Guid.Empty)).WithMessage("UserIds must not contain an empty id");
    }
}
