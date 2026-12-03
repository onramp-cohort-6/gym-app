using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Queries.GetWebhookDelivery;

public sealed class GetWebhookDeliveryQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IWebhookRepository webhookRepository) : IRequestHandler<GetWebhookDeliveryQuery, Result<WebhookDeliveryDetailResponse>>
{
    public async Task<Result<WebhookDeliveryDetailResponse>> Handle(GetWebhookDeliveryQuery request, CancellationToken cancellationToken)
    {
        var access = await WebhookAccess.RequireAdminAsync(callerContextService, membershipRepository, request.WorkspaceId, cancellationToken);
        if (!access.IsSuccess)
            return Result<WebhookDeliveryDetailResponse>.Failure(access.Error);

        var subscription = await webhookRepository.GetByIdAsync(request.WorkspaceId, request.WebhookId, cancellationToken);
        if (subscription is null)
            return Result<WebhookDeliveryDetailResponse>.Failure(WebhookAccess.NotFound);

        var delivery = await webhookRepository.GetDeliveryAsync(subscription.Id, request.DeliveryId, cancellationToken);
        return delivery is null
            ? Result<WebhookDeliveryDetailResponse>.Failure(Error.NotFound("Webhook.DeliveryNotFound", "Delivery not found."))
            : Result<WebhookDeliveryDetailResponse>.Success(WebhookDeliveryDetailResponse.From(delivery));
    }
}
