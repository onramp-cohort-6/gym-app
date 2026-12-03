using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Queries.GetWebhook;

public sealed class GetWebhookQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IWebhookRepository webhookRepository) : IRequestHandler<GetWebhookQuery, Result<WebhookResponse>>
{
    public async Task<Result<WebhookResponse>> Handle(GetWebhookQuery request, CancellationToken cancellationToken)
    {
        var access = await WebhookAccess.RequireAdminAsync(callerContextService, membershipRepository, request.WorkspaceId, cancellationToken);
        if (!access.IsSuccess)
            return Result<WebhookResponse>.Failure(access.Error);

        var subscription = await webhookRepository.GetByIdAsync(request.WorkspaceId, request.WebhookId, cancellationToken);
        return subscription is null
            ? Result<WebhookResponse>.Failure(WebhookAccess.NotFound)
            : Result<WebhookResponse>.Success(WebhookResponse.From(subscription));
    }
}
