using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Application.Common.Webhooks;
using Core.Application.Features.Webhooks.Common;
using Core.Domain.Webhooks;

namespace Core.Application.Features.Webhooks.Commands.SendWebhookTestEvent;

public sealed class SendWebhookTestEventCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IWebhookRepository webhookRepository,
    IWebhookDeliveryProcessor processor,
    IActivityLogService activityLogService,
    IOptions<WebhookOptions> options) : IRequestHandler<SendWebhookTestEventCommand, Result<WebhookDeliveryDetailResponse>>
{
    public async Task<Result<WebhookDeliveryDetailResponse>> Handle(SendWebhookTestEventCommand request, CancellationToken cancellationToken)
    {
        var access = await WebhookAccess.RequireAdminAsync(callerContextService, membershipRepository, request.WorkspaceId, cancellationToken);
        if (!access.IsSuccess)
            return Result<WebhookDeliveryDetailResponse>.Failure(access.Error);
        var caller = access.Value!;

        var subscription = await webhookRepository.GetByIdAsync(request.WorkspaceId, request.WebhookId, cancellationToken);
        if (subscription is null)
            return Result<WebhookDeliveryDetailResponse>.Failure(WebhookAccess.NotFound);

        var now = DateTimeOffset.UtcNow;
        var recent = await webhookRepository.CountTestDeliveriesSinceAsync(subscription.Id, now.AddMinutes(-1), cancellationToken);
        if (recent >= options.Value.TestEventsPerMinute)
        {
            return Result<WebhookDeliveryDetailResponse>.Failure(Error.Conflict(
                "Webhook.TestTooFrequent", "Too many test events. Wait a minute and try again."));
        }

        var eventId = Guid.NewGuid();
        var payload = WebhookPayload.Build(
            eventId, WebhookEventCatalog.Types.Test, now, request.WorkspaceId, "Webhook", subscription.Id, "Test", caller.UserId,
            JsonSerializer.Serialize(new { message = "This is a test event from your workspace webhook settings." }),
            options.Value.MaxPayloadBytes);

        var delivery = new WebhookDelivery
        {
            Id = Guid.NewGuid(),
            WebhookSubscriptionId = subscription.Id,
            WorkspaceId = request.WorkspaceId,
            EventId = eventId,
            EventType = WebhookEventCatalog.Types.Test,
            Payload = payload,
            Status = WebhookDeliveryStatus.Pending,
            IsTest = true,
            NextAttemptAt = now,
            CreatedAt = now,
        };
        webhookRepository.AddDelivery(delivery);
        await webhookRepository.SaveChangesAsync(cancellationToken);

        await processor.ProcessAsync(delivery.Id, cancellationToken);

        var finished = await webhookRepository.GetDeliveryAsync(subscription.Id, delivery.Id, cancellationToken) ?? delivery;

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "Webhook",
            entityId: subscription.Id,
            action: "TestEventSent",
            metadata: JsonSerializer.Serialize(new { status = finished.Status.ToString(), statusCode = finished.LastStatusCode }),
            cancellationToken: cancellationToken);

        return Result<WebhookDeliveryDetailResponse>.Success(WebhookDeliveryDetailResponse.From(finished));
    }
}
