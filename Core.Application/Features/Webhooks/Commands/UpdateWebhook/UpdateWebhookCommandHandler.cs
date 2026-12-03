using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Commands.UpdateWebhook;

public sealed class UpdateWebhookCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IWebhookRepository webhookRepository,
    IWebhookUrlGuard urlGuard,
    IActivityLogService activityLogService) : IRequestHandler<UpdateWebhookCommand, Result<WebhookResponse>>
{
    public async Task<Result<WebhookResponse>> Handle(UpdateWebhookCommand request, CancellationToken cancellationToken)
    {
        var access = await WebhookAccess.RequireAdminAsync(callerContextService, membershipRepository, request.WorkspaceId, cancellationToken);
        if (!access.IsSuccess)
            return Result<WebhookResponse>.Failure(access.Error);
        var caller = access.Value!;

        var subscription = await webhookRepository.GetByIdAsync(request.WorkspaceId, request.WebhookId, cancellationToken);
        if (subscription is null)
            return Result<WebhookResponse>.Failure(WebhookAccess.NotFound);

        var url = request.Url.Trim();
        var urlChanged = !string.Equals(url, subscription.Url, StringComparison.Ordinal);
        var turningOn = request.IsEnabled && !subscription.IsEnabled;
        if (urlChanged || turningOn)
        {
            var guard = await urlGuard.ValidateAsync(url, cancellationToken);
            if (!guard.IsSuccess)
                return Result<WebhookResponse>.Failure(guard.Error);
        }

        subscription.Name = request.Name.Trim();
        subscription.Url = url;
        subscription.EventTypes = request.EventTypes.Distinct(StringComparer.Ordinal).ToList();
        subscription.IsEnabled = request.IsEnabled;
        if (turningOn)
        {
            subscription.DisabledReason = null;
            subscription.ConsecutiveFailures = 0;
        }
        if (!request.IsEnabled)
            subscription.DisabledReason = null; // an admin's own switch-off is not a system disable

        await webhookRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "Webhook",
            entityId: subscription.Id,
            action: "Updated",
            metadata: JsonSerializer.Serialize(new
            {
                name = subscription.Name,
                host = new Uri(subscription.Url).Host,
                eventTypes = subscription.EventTypes,
                isEnabled = subscription.IsEnabled,
            }),
            cancellationToken: cancellationToken);

        return Result<WebhookResponse>.Success(WebhookResponse.From(subscription));
    }
}
