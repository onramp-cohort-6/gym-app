using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Webhooks.Common;

/// <summary>The one authorization rule of the webhook surface: platform admin or Admin-level member of that very workspace.</summary>
public static class WebhookAccess
{
    public static async Task<Result<CallerContext>> RequireAdminAsync(
        ICallerContextService callerContextService,
        IWorkspaceMembershipRepository membershipRepository,
        Guid workspaceId,
        CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CallerContext>.Failure(callerResult.Error);

        if (!await WorkspaceAdminGuard.IsAdminAsync(callerResult.Value!, workspaceId, membershipRepository, cancellationToken))
        {
            return Result<CallerContext>.Failure(
                Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to manage its webhooks."));
        }

        return callerResult;
    }

    public static readonly Error NotFound = Error.NotFound("Webhook.NotFound", "Webhook not found.");
}
