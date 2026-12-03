using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Webhooks;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Queries.GetWebhookEventTypes;

public sealed class GetWebhookEventTypesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository) : IRequestHandler<GetWebhookEventTypesQuery, Result<List<WebhookEventTypeResponse>>>
{
    public async Task<Result<List<WebhookEventTypeResponse>>> Handle(GetWebhookEventTypesQuery request, CancellationToken cancellationToken)
    {
        var access = await WebhookAccess.RequireAdminAsync(callerContextService, membershipRepository, request.WorkspaceId, cancellationToken);
        if (!access.IsSuccess)
            return Result<List<WebhookEventTypeResponse>>.Failure(access.Error);

        return Result<List<WebhookEventTypeResponse>>.Success(
            WebhookEventCatalog.All.Select(e => new WebhookEventTypeResponse(e.Key, e.Title, e.Description)).ToList());
    }
}
