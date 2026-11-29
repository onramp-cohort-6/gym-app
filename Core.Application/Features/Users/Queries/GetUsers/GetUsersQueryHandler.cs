using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Users.Queries.GetUsers;

public sealed class GetUsersQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IUserQueryRepository userQueryRepository) : IRequestHandler<GetUsersQuery, Result<PagedUsersResponse>>
{
    public async Task<Result<PagedUsersResponse>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedUsersResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var isPlatformAdmin = caller.IsPlatformAdmin;
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1 ? 50 : request.PageSize > 200 ? 200 : request.PageSize;

        List<UserListRow> rows;
        int totalCount;

        if (isPlatformAdmin)
        {
            // SuperAdmin keeps the full system-wide view — every workspace, unaffected by the
            // "connections" scoping below.
            List<Guid>? visibleWorkspaceIds = null;

            if (request.WorkspaceId is not null)
            {
                if (!await workspaceRepository.ExistsAsync(request.WorkspaceId.Value, cancellationToken))
                    return Result<PagedUsersResponse>.Failure(Error.Forbidden("Users.OutOfScope", "Workspace is out of scope."));

                visibleWorkspaceIds = [request.WorkspaceId.Value];
            }

            (rows, totalCount) = await userQueryRepository.GetUsersInWorkspacesAsync(
                visibleWorkspaceIds, includeDeleted: true, page: page, pageSize: pageSize,
                preferredWorkspaceId: request.WorkspaceId, callerWorkspaceId: caller.WorkspaceId,
                callerUserId: null, cancellationToken: cancellationToken);
        }
        else
        {
            // "Connections" — everyone who shares at least one active workspace with the
            // caller, replacing the old workspace-hierarchy visibility (which meant nothing under
            // Phase 19's many-workspace-per-person model). request.WorkspaceId narrows that down to
            // "shares specifically this workspace with me" (the Users page's own filter) — but
            // an explicit filter onto a workspace the caller isn't even a member of is still a
            // hard error, not a silently-empty list (same reasoning the old workspace-scope check
            // had: an out-of-scope request should be loud, not indistinguishable from "no results").
            if (request.WorkspaceId is not null)
            {
                var callerMembership = await workspaceMembershipRepository.GetAsync(caller.UserId, request.WorkspaceId.Value, cancellationToken);
                if (callerMembership is null || !callerMembership.IsActive)
                    return Result<PagedUsersResponse>.Failure(Error.Forbidden("Users.OutOfScope", "Workspace is out of scope."));
            }

            var connectedUserIds = await workspaceMembershipRepository.GetConnectedUserIdsAsync(
                caller.UserId, request.WorkspaceId, cancellationToken);

            (rows, totalCount) = await userQueryRepository.GetUsersByIdsAsync(
                connectedUserIds, includeDeleted: false, page: page, pageSize: pageSize,
                preferredWorkspaceId: request.WorkspaceId, callerWorkspaceId: caller.WorkspaceId,
                callerUserId: caller.UserId, cancellationToken: cancellationToken);
        }

        // Non-platform: compare the listed user's level in the chosen (shared) workspace with
        // the caller's level in that same workspace — hide users at or above it.
        var items = rows
            .Where(u => isPlatformAdmin || u.RoleLevel > (u.CallerRoleLevel ?? int.MaxValue))
            .Select(ToResponse)
            .ToList();

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<PagedUsersResponse>.Success(new PagedUsersResponse(items, page, pageSize, totalCount, totalPages));
    }

    private static UserResponse ToResponse(UserListRow u) =>
        new(u.Id, u.Email, u.FirstName, u.LastName, u.RoleId, u.RoleLevel, u.WorkspaceId,
            u.IsActive, u.IsDeleted, u.IsPlatformAdmin, u.WorkspaceCount, u.ProfilePicUrl, u.Username,
            u.DateOfBirth, u.Addresses, u.SocialLinks, u.PhoneNumbers);
}
