using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Commands.DeleteWebhook;

public sealed class DeleteWebhookCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IWebhookRepository webhookRepository,
    IActivityLogService activityLogService) : IRequestHandler<DeleteWebhookCommand, Result>
{
    public async Task<Result> Handle(DeleteWebhookCommand request, CancellationToken cancellationToken)
    {
        var access = await WebhookAccess.RequireAdminAsync(callerContextService, membershipRepository, request.WorkspaceId, cancellationToken);
        if (!access.IsSuccess)
            return Result.Failure(access.Error);

        var subscription = await webhookRepository.GetByIdAsync(request.WorkspaceId, request.WebhookId, cancellationToken);
        if (subscription is null)
            return Result.Failure(WebhookAccess.NotFound);

        webhookRepository.Remove(subscription);
        await webhookRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: access.Value!.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "Webhook",
            entityId: subscription.Id,
            action: "Deleted",
            metadata: JsonSerializer.Serialize(new { name = subscription.Name }),
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
