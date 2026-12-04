using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Users.Commands.DeleteUser;

namespace Core.Application.Features.Users.Commands.BulkDeleteUsers;

public sealed class BulkDeleteUsersCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IUserScopeAuthorizer userScopeAuthorizer,
    IActivityLogService activityLogService,
    ILogger<BulkDeleteUsersCommandHandler> logger) : IRequestHandler<BulkDeleteUsersCommand, Result<BulkDeleteUsersResponse>>
{
    public async Task<Result<BulkDeleteUsersResponse>> Handle(BulkDeleteUsersCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<BulkDeleteUsersResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var ids = request.UserIds.Distinct().ToList();

        // One tracked read for the whole batch (was one lookup per user from the client).
        var users = (await userRepository.GetByIdsAsync(ids, cancellationToken)).ToDictionary(u => u.Id);

        var results = new List<BulkDeleteUserResult>(ids.Count);
        foreach (var id in ids)
        {
            if (!users.TryGetValue(id, out var user) || user.IsDeleted)
            {
                results.Add(new BulkDeleteUserResult(id, false, "Users.NotFound", "User not found."));
                continue;
            }

            // Same rules as the single delete. Each user is checked and saved on its own, so the "last active platform admin"
            // count always sees the deletions already made earlier in this batch.
            var allowed = await UserDeletionGuard.CheckAsync(caller, user, userScopeAuthorizer, userRepository, cancellationToken);
            if (!allowed.IsSuccess)
            {
                results.Add(new BulkDeleteUserResult(id, false, allowed.Error.Code, allowed.Error.Message));
                continue;
            }

            user.IsDeleted = true;
            user.IsActive = false;
            await userRepository.SaveChangesAsync(cancellationToken);

            await activityLogService.LogAsync(
                userId: caller.UserId,
                workspaceId: caller.WorkspaceId,
                entityType: "User",
                entityId: user.Id,
                action: "Deleted",
                metadata: "{\"bulk\":true}",
                cancellationToken: cancellationToken);

            results.Add(new BulkDeleteUserResult(id, true, null, null));
        }

        var deleted = results.Count(r => r.Success);
        logger.LogInformation(
            "Bulk user delete — Requested={Requested} Deleted={Deleted} Failed={Failed} by CallerUserId={CallerId}",
            results.Count, deleted, results.Count - deleted, caller.UserId);

        return Result<BulkDeleteUsersResponse>.Success(
            new BulkDeleteUsersResponse(results.Count, deleted, results.Count - deleted, results));
    }
}
