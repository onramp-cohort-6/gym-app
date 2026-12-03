using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Queries.GetWebhookDeliveries;

public sealed class GetWebhookDeliveriesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IWebhookRepository webhookRepository) : IRequestHandler<GetWebhookDeliveriesQuery, Result<PagedWebhookDeliveriesResponse>>
{
    public async Task<Result<PagedWebhookDeliveriesResponse>> Handle(GetWebhookDeliveriesQuery request, CancellationToken cancellationToken)
    {
        var access = await WebhookAccess.RequireAdminAsync(callerContextService, membershipRepository, request.WorkspaceId, cancellationToken);
        if (!access.IsSuccess)
            return Result<PagedWebhookDeliveriesResponse>.Failure(access.Error);

        if (request.Page < 1 || request.PageSize is < 1 or > 100)
        {
            return Result<PagedWebhookDeliveriesResponse>.Failure(
                Error.Validation("Webhook.InvalidPage", "Page must be positive and pageSize must be between 1 and 100."));
        }
        if (request.Status is { } status && !Enum.IsDefined(status))
            return Result<PagedWebhookDeliveriesResponse>.Failure(Error.Validation("Webhook.InvalidStatus", "Invalid delivery status."));

        var subscription = await webhookRepository.GetByIdAsync(request.WorkspaceId, request.WebhookId, cancellationToken);
        if (subscription is null)
            return Result<PagedWebhookDeliveriesResponse>.Failure(WebhookAccess.NotFound);

        var (items, total) = await webhookRepository.GetDeliveriesAsync(subscription.Id, request.Status, request.Page, request.PageSize, cancellationToken);
        return Result<PagedWebhookDeliveriesResponse>.Success(new PagedWebhookDeliveriesResponse(
            items.Select(WebhookDeliverySummaryResponse.From).ToList(), request.Page, request.PageSize, total));
    }
}
