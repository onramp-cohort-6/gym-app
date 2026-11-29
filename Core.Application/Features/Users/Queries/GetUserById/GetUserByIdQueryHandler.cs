using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Users.Queries.GetUsers;

namespace Core.Application.Features.Users.Queries.GetUserById;

public sealed class GetUserByIdQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IUserQueryRepository userQueryRepository) : IRequestHandler<GetUserByIdQuery, Result<UserResponse>>
{
    public async Task<Result<UserResponse>> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<UserResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var row = await userQueryRepository.GetUserByIdAsync(
            request.UserId, preferredWorkspaceId: null, callerWorkspaceId: caller.WorkspaceId,
            callerUserId: caller.IsPlatformAdmin ? null : caller.UserId, cancellationToken);

        if (row is null || row.IsDeleted)
        {
            return Result<UserResponse>.Failure(Error.NotFound("Users.NotFound", "User not found."));
        }

        // A3 (Decision 4): visible to a platform admin, to the user themself, or to anyone who
        // shares an active workspace membership with the target — the same "connections" rule
        // GetUsersQuery uses — and only while the target sits strictly below the caller's level
        // in the chosen shared workspace, the same level rule the list applies.
        if (!caller.IsPlatformAdmin && request.UserId != caller.UserId)
        {
            var connectedUserIds = await workspaceMembershipRepository.GetConnectedUserIdsAsync(caller.UserId, null, cancellationToken);
            if (!connectedUserIds.Contains(request.UserId))
            {
                return Result<UserResponse>.Failure(Error.Forbidden("Users.OutOfScope", "User is out of scope."));
            }

            // The row already carries both levels for the chosen shared workspace — the
            // target's (RoleLevel) and the caller's (CallerRoleLevel) — so the list's filter
            // needs no extra query: a co-member at or above the caller's level is hidden.
            if (row.RoleLevel <= (row.CallerRoleLevel ?? int.MaxValue))
            {
                return Result<UserResponse>.Failure(Error.Forbidden("Users.OutOfScope", "User is out of scope."));
            }
        }

        return Result<UserResponse>.Success(
            new UserResponse(
                row.Id, row.Email, row.FirstName, row.LastName, row.RoleId, row.RoleLevel, row.WorkspaceId,
                row.IsActive, row.IsDeleted, row.IsPlatformAdmin, row.WorkspaceCount, row.ProfilePicUrl, row.Username,
                row.DateOfBirth, row.Addresses, row.SocialLinks, row.PhoneNumbers));
    }
}
