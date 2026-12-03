using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Queries.GetWebhooks;

public sealed class GetWebhooksQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IWebhookRepository webhookRepository) : IRequestHandler<GetWebhooksQuery, Result<List<WebhookResponse>>>
{
    public async Task<Result<List<WebhookResponse>>> Handle(GetWebhooksQuery request, CancellationToken cancellationToken)
    {
        var access = await WebhookAccess.RequireAdminAsync(callerContextService, membershipRepository, request.WorkspaceId, cancellationToken);
        if (!access.IsSuccess)
            return Result<List<WebhookResponse>>.Failure(access.Error);

        var items = await webhookRepository.GetByWorkspaceAsync(request.WorkspaceId, cancellationToken);
        return Result<List<WebhookResponse>>.Success(items.Select(WebhookResponse.From).ToList());
    }
}
